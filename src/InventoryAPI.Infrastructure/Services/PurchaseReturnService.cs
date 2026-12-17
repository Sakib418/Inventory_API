using InventoryAPI.Application.Exceptions;
using InventoryAPI.Application.DTOs.Purchase;
using InventoryAPI.Application.Interfaces;
using InventoryAPI.Domain.Entities;
using InventoryAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InventoryAPI.Infrastructure.Services
{
    public class PurchaseReturnService : BaseService, IPurchseReturnService
    {
        private readonly IStoredProcedureExecutor<PurchaseReturn> _repository;
        private readonly IStoredProcedureExecutor<PurchaseReturnDetail> _detailRepository;
        private readonly IStoredProcedureExecutor<PurchaseReturnDTO> _purchaseReturnDto;
        private readonly IStoredProcedureExecutor<InvoiceWisePurchaseDetailDTO> _invoiceWiseDetailDto;

        public PurchaseReturnService(
            IStoredProcedureExecutor<PurchaseReturn> repository,
            IStoredProcedureExecutor<PurchaseReturnDetail> detailRepository,
            IStoredProcedureExecutor<PurchaseReturnDTO> purchaseReturnDto,
            IStoredProcedureExecutor<InvoiceWisePurchaseDetailDTO> invoiceWiseDetailDto,
            InventoryDbContext context) : base(context)
        {
            _repository = repository;
            _detailRepository = detailRepository;
            _purchaseReturnDto = purchaseReturnDto;
            _invoiceWiseDetailDto = invoiceWiseDetailDto;
        }

        /// <summary>
        /// Posts a purchase return atomically. <c>sp_AddPurchaseReturnDetail</c> refuses a line that
        /// returns more than the batch still holds (bought, less sold, plus sales returns, less
        /// earlier supplier returns) or more than is on hand; any rejection rolls back the return.
        /// </summary>
        public Task<int> AddAsync(PurchaseReturn purchaseReturn)
        {
            RequireLines(purchaseReturn.PurchaseReturnDetails, "purchase return", d => d.Quantity);
            purchaseReturn.TotalReturnAmount = DocumentTotals.ReturnTotal(
                purchaseReturn.TotalReturnAmount, purchaseReturn.PurchaseReturnDetails.Select(d => (d.Quantity, d.UnitPrice)).ToList());
            return ExecuteInTransactionAsync(() => PostPurchaseReturnAsync(purchaseReturn));
        }

        private async Task<int> PostPurchaseReturnAsync(PurchaseReturn purchaseReturn)
        {
            var headerId = await _repository.ExecuteScalarAsync("sp_AddPurchaseReturnHeader", new
            {
                purchaseReturn.PurchaseID,
                purchaseReturn.Reason,
                purchaseReturn.UserID,
                purchaseReturn.TotalReturnAmount,
                purchaseReturn.SupplierID,
            });

            foreach (var detail in purchaseReturn.PurchaseReturnDetails)
            {
                detail.PurchaseReturnID = headerId;
                await AddDetailAsync(detail);
            }

            return headerId;
        }

        /// <summary>
        /// Deletes a purchase return and reverses its effect — the inverse of
        /// <c>sp_AddPurchaseReturnDetail</c>, which decrements both <c>Products.SIH</c> and
        /// the originating GRN line's <c>BalanceQty</c>.
        /// </summary>
        /// <remarks>Its ledger voucher is reversed on its original date (<c>usp_ReverseDocument</c>).</remarks>
        public Task<bool> DeleteAsync(int id, string? deletedBy) => ExecuteInTransactionAsync(async () =>
        {
            var header = await _context.PurchaseReturns
                .Include(r => r.PurchaseReturnDetails)
                .FirstOrDefaultAsync(r => r.PurchaseReturnID == id);

            if (header is null)
                return false;

            await LockProductsAsync(header.PurchaseReturnDetails.Select(d => d.ProductID));

            await _repository.ExecuteNonQueryAsync("usp_ReverseDocument",
                new { SourceType = "PurchaseReturn", SourceID = id, UserID = deletedBy ?? "unknown" });

            foreach (var line in header.PurchaseReturnDetails)
            {
                await AdjustStockAsync(line.ProductID, line.Quantity);
                await AdjustBalanceQtyAsync(line.PurchaseDetailID, line.Quantity);
            }

            _context.PurchaseReturnDetails.RemoveRange(header.PurchaseReturnDetails);
            _context.PurchaseReturns.Remove(header);

            await _context.SaveChangesAsync();
            return true;
        });

        public async Task<IEnumerable<PurchaseReturnDTO>> GetAllAsync()
            => await _purchaseReturnDto.GetAllAsync("sp_GetAllPurchaseReturnsWithDetails");

        public Task<PurchaseReturnDTO?> GetByIdAsync(int id)
            => _purchaseReturnDto.GetByIdAsync("sp_GetAllPurchaseReturnsWithDetails", new { PurchaseReturnID = id });

        public Task<int> UpdateAsync(PurchaseReturn purchaseReturn) => ExecuteInTransactionAsync(async () =>
        {
            var header = await _context.PurchaseReturns
                .FirstOrDefaultAsync(r => r.PurchaseReturnID == purchaseReturn.PurchaseReturnID);

            if (header is null)
                return 0;

            header.Reason = purchaseReturn.Reason;
            header.TotalReturnAmount = purchaseReturn.TotalReturnAmount;
            header.SupplierID = purchaseReturn.SupplierID;
            await _context.SaveChangesAsync();

            foreach (var detail in purchaseReturn.PurchaseReturnDetails)
            {
                if (detail.PRDetailID == 0)
                {
                    detail.PurchaseReturnID = header.PurchaseReturnID;
                    await AddDetailAsync(detail);
                    continue;
                }

                var existing = await _context.PurchaseReturnDetails
                    .FirstOrDefaultAsync(d => d.PRDetailID == detail.PRDetailID);
                if (existing is null)
                    continue;

                // Move stock and the GRN balance by the difference, so the net effect matches
                // what sp_AddPurchaseReturnDetail would have applied for the new quantity.
                var delta = detail.Quantity - existing.Quantity;
                if (delta != 0)
                {
                    await AdjustStockAsync(existing.ProductID, -delta);
                    await AdjustBalanceQtyAsync(existing.PurchaseDetailID, -delta);
                }

                existing.Quantity = detail.Quantity;
                existing.UnitPrice = detail.UnitPrice;
                await _context.SaveChangesAsync();
            }

            return header.PurchaseReturnID;
        });

        public async Task<IEnumerable<InvoiceWisePurchaseDetailDTO?>> GetInvoiceWisePurchaseDetailAsync(int id)
            => await _invoiceWiseDetailDto.GetAllAsync("sp_GetPurchaseDetailByPurchaseID", new { PurchaseID = id });

        private Task AddDetailAsync(PurchaseReturnDetail detail)
            => _detailRepository.ExecuteScalarAsync("sp_AddPurchaseReturnDetail", new
            {
                detail.PurchaseReturnID,
                detail.ProductID,
                detail.Quantity,
                detail.UnitPrice,
                PurchaseDetailId = detail.PurchaseDetailID,
            });

        private async Task AdjustBalanceQtyAsync(int? purchaseDetailId, decimal delta)
        {
            if (purchaseDetailId is null)
                return;

            var line = await _context.PurchaseDetails
                .FirstOrDefaultAsync(d => d.PurchaseDetailID == purchaseDetailId);
            if (line is not null)
                line.BalanceQty += delta;
        }
    }
}
