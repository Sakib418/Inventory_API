using InventoryAPI.Application.DTOs.Sales;
using InventoryAPI.Application.Exceptions;
using InventoryAPI.Application.Interfaces;
using InventoryAPI.Domain.Entities;
using InventoryAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InventoryAPI.Infrastructure.Services
{
    public class SalesService : BaseService, ISalesService
    {
        private readonly IStoredProcedureExecutor<Sale> _salesRepository;
        private readonly IStoredProcedureExecutor<SaleDetail> _salesDetailRepository;
        private readonly IStoredProcedureExecutor<SalesWiseGRNDetail> _salesWiseGrnRepository;
        private readonly IStoredProcedureExecutor<SalesDTO> _salesDto;
        private readonly IStoredProcedureExecutor<ItemWiseGRN> _itemWiseGrn;

        public SalesService(
            IStoredProcedureExecutor<Sale> salesRepository,
            IStoredProcedureExecutor<SaleDetail> salesDetailRepository,
            IStoredProcedureExecutor<ItemWiseGRN> itemWiseGrn,
            InventoryDbContext context,
            IStoredProcedureExecutor<SalesDTO> salesDto,
            IStoredProcedureExecutor<SalesWiseGRNDetail> salesWiseGrnRepository) : base(context)
        {
            _salesRepository = salesRepository;
            _salesDetailRepository = salesDetailRepository;
            _salesDto = salesDto;
            _itemWiseGrn = itemWiseGrn;
            _salesWiseGrnRepository = salesWiseGrnRepository;
        }

        /// <summary>
        /// Posts a sale in one transaction: the header (invoice number + ledger entries), every
        /// line (which draws down <c>Products.SIH</c>, refusing to go below zero) and the batch
        /// allocations (each refused if the batch has too little left). Any failure rolls the
        /// whole sale back.
        /// </summary>
        public Task<int> AddAsync(Sale sale, string? postedBy = null)
        {
            ValidateSale(sale);
            return ExecuteInTransactionAsync(() => PostSaleAsync(sale, postedBy));
        }

        /// <summary>
        /// Every unit sold must be allocated to a purchase batch, and only units that are sold:
        /// per product, the allocated quantities must add up to the quantity on the lines.
        /// Without this the batches drift away from <c>Products.SIH</c>.
        /// </summary>
        private static void ValidateSale(Sale sale)
        {
            RequireLines(sale.SaleDetails, "sale", d => d.Quantity);
            DocumentTotals.ApplyTo(sale); // header figures from the lines, or a 400

            var allocations = sale.SalesWiseGRNDetails;
            if (allocations.Any(a => a.SalesQty <= 0))
                throw new BusinessRuleException("Every batch allocation needs a quantity greater than zero.");

            var sold = sale.SaleDetails.GroupBy(d => d.ProductID).ToDictionary(g => g.Key, g => g.Sum(d => d.Quantity));
            var allocated = allocations.GroupBy(a => a.ProductID).ToDictionary(g => g.Key, g => g.Sum(a => a.SalesQty));

            foreach (var productId in sold.Keys.Union(allocated.Keys))
            {
                var soldQty = sold.GetValueOrDefault(productId);
                var allocatedQty = allocated.GetValueOrDefault(productId);
                if (soldQty != allocatedQty)
                    throw new BusinessRuleException(
                        $"Product {productId}: {soldQty:0.##} sold but {allocatedQty:0.##} allocated to purchase batches. The two must match.");
            }
        }

        private async Task<int> PostSaleAsync(Sale sale, string? postedBy)
        {
            var id = await _salesRepository.ExecuteScalarAsync("sp_AddSales", new
            {
                sale.CustomerID,
                sale.Subtotal,
                sale.Discount,
                sale.VAT,
                sale.PaidAmount,
                sale.UserID,
                PostedBy = postedBy,
                sale.PaymentLedgerID,
                sale.ChequeNo,
                sale.ChequeDate,
            });

            foreach (var item in sale.SaleDetails)
            {
                item.SaleID = id;
                await _salesDetailRepository.ExecuteScalarAsync("sp_AddSalesItem", new
                {
                    SaleID = id,
                    item.ProductID,
                    item.Quantity,
                    item.UnitPrice,
                    item.ItemDiscount,
                });
            }

            foreach (var item in sale.SalesWiseGRNDetails)
            {
                item.SalesInvoiceID = id;
                await _salesWiseGrnRepository.ExecuteScalarAsync("SaveSalesWiseGRNDetail", new
                {
                    SalesInvoiceID = id,
                    item.ProductID,
                    item.PurchaseID,
                    item.SalesQty,
                });
            }

            return id;
        }

        /// <summary>
        /// Deletes a sale: its stock goes back (the inverse of <c>sp_AddSalesItem</c>), its batch
        /// allocations are released, and every ledger voucher it posted is reversed on its original
        /// date (<c>usp_ReverseDocument</c>), all in one transaction.
        /// </summary>
        /// <remarks>
        /// A sale with a customer return is refused: the returned units are already back in stock,
        /// so putting the whole sale back would count them twice.
        /// </remarks>
        public Task<bool> DeleteAsync(int id, string? deletedBy) => ExecuteInTransactionAsync(async () =>
        {
            var sale = await _context.Sales
                .Include(s => s.SaleDetails)
                .FirstOrDefaultAsync(s => s.SaleID == id);

            if (sale is null)
                return false;

            await LockProductsAsync(sale.SaleDetails.Select(d => d.ProductID));

            if (await _context.SalesReturns.AnyAsync(r => r.SaleID == id))
                throw new BusinessRuleException("This sale has a customer return against it, so it can't be deleted.");

            await _salesRepository.ExecuteNonQueryAsync("usp_ReverseDocument",
                new { SourceType = "Sale", SourceID = id, UserID = deletedBy ?? "unknown" });

            foreach (var line in sale.SaleDetails)
                await AdjustStockAsync(line.ProductID, line.Quantity);

            var grnLines = await _context.SalesWiseGRNDetails
                .Where(g => g.SalesInvoiceID == id).ToListAsync();
            _context.SalesWiseGRNDetails.RemoveRange(grnLines);

            _context.SaleDetails.RemoveRange(sale.SaleDetails);
            _context.Sales.Remove(sale);

            await _context.SaveChangesAsync();
            return true;
        });

        public async Task<IEnumerable<SalesDTO>> GetAllAsync()
            => await _salesDto.GetAllAsync("sp_GetAllSales");

        public Task<SalesDTO?> GetByIdAsync(int id)
            => _salesDto.GetByIdAsync("sp_GetAllSales", new { SaleID = id });

        /// <summary>
        /// Updates the sale header only. Line items are not re-posted here, because changing
        /// them has to move stock and re-allocate GRN batches — delete and re-enter instead.
        /// </summary>
        public async Task<int> UpdateAsync(Sale sale)
        {
            var existing = await _context.Sales.FirstOrDefaultAsync(s => s.SaleID == sale.SaleID);
            if (existing is null)
                return 0;

            existing.CustomerID = sale.CustomerID;
            existing.SaleDate = sale.SaleDate;
            existing.Subtotal = sale.Subtotal;
            existing.Discount = sale.Discount;
            existing.VAT = sale.VAT;
            existing.PaidAmount = sale.PaidAmount;
            existing.PaymentLedgerID = sale.PaymentLedgerID;
            existing.ChequeNo = sale.ChequeNo;
            existing.ChequeDate = sale.ChequeDate;

            await _context.SaveChangesAsync();
            return existing.SaleID;
        }

        public async Task<IEnumerable<ItemWiseGRN>> GetPurchaseByItemId(int ProductID)
            => await _itemWiseGrn.GetAllAsync("sp_GetPurchaseByItemID", new { ProductID });
    }
}
