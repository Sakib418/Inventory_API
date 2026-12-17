using InventoryAPI.Application.Exceptions;
using InventoryAPI.Application.DTOs.Purchase;
using InventoryAPI.Application.Interfaces;
using InventoryAPI.Domain.Entities;
using InventoryAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InventoryAPI.Infrastructure.Services
{
    public class PurchaseService : BaseService, IPurchaseService
    {
        private readonly IStoredProcedureExecutor<Purchase> _purchaseRepository;
        private readonly IStoredProcedureExecutor<PurchaseDetail> _purchaseDetailRepository;
        private readonly IStoredProcedureExecutor<PurchaseDto> _purchaseDtoRepository;

        public PurchaseService(
            IStoredProcedureExecutor<Purchase> purchaseRepository,
            IStoredProcedureExecutor<PurchaseDetail> purchaseDetailRepository,
            IStoredProcedureExecutor<PurchaseDto> purchaseDtoRepository,
            InventoryDbContext context) : base(context)
        {
            _purchaseRepository = purchaseRepository;
            _purchaseDetailRepository = purchaseDetailRepository;
            _purchaseDtoRepository = purchaseDtoRepository;
        }

        /// <summary>
        /// Posts a purchase. The procedure allocates the invoice number via
        /// <c>usp_NextDocumentNumber</c> and writes the supplier ledger entries.
        /// </summary>
        public Task<int> AddAsync(Purchase purchase, string? postedBy = null)
        {
            RequireLines(purchase.PurchaseDetails, "purchase", d => d.Quantity);
            DocumentTotals.ApplyTo(purchase); // header figures from the lines, or a 400
            return ExecuteInTransactionAsync(() => PostPurchaseAsync(purchase, postedBy));
        }

        /// <summary>Header and every GRN line commit together, or not at all.</summary>
        private async Task<int> PostPurchaseAsync(Purchase purchase, string? postedBy)
        {
            var purchaseId = await _purchaseRepository.ExecuteScalarAsync("sp_AddPurchase", new
            {
                purchase.SupplierID,
                purchase.PurchaseDate,
                purchase.SupplierInvoiceNo,
                purchase.Subtotal,
                purchase.Discount,
                purchase.VAT,
                purchase.PaidAmount,
                purchase.PaymentLedgerID,
                purchase.UserID,
                PostedBy = postedBy,
                purchase.Note,
            });

            foreach (var detail in purchase.PurchaseDetails)
            {
                detail.PurchaseID = purchaseId;
                await AddDetailAsync(detail);
            }

            return purchaseId;
        }

        /// <summary>Adds a GRN line, increments <c>Products.SIH</c> and seeds <c>BalanceQty</c>.</summary>
        private Task AddDetailAsync(PurchaseDetail detail)
            => _purchaseDetailRepository.ExecuteNonQueryAsync("sp_AddPurchaseItem", new
            {
                detail.PurchaseID,
                detail.ProductID,
                detail.Quantity,
                detail.UnitPrice,
            });

        /// <summary>
        /// Deletes a purchase and reverses its stock effect — the inverse of
        /// <c>sp_AddPurchaseItem</c>, which increments <c>Products.SIH</c> per line.
        /// </summary>
        /// <remarks>
        /// Every ledger voucher it posted (the purchase and any payment) is reversed on its original
        /// date by <c>usp_ReverseDocument</c>. Refused once anything came out of the batch: units
        /// sold from it or returned to the supplier can't be un-received.
        /// </remarks>
        public Task<bool> DeleteAsync(int id, string? deletedBy) => ExecuteInTransactionAsync(async () =>
        {
            var purchase = await _context.Purchases
                .Include(p => p.PurchaseDetails)
                .FirstOrDefaultAsync(p => p.PurchaseID == id);

            if (purchase is null)
                return false;

            await LockProductsAsync(purchase.PurchaseDetails.Select(d => d.ProductID));

            if (await _context.SalesWiseGRNDetails.AnyAsync(g => g.PurchaseID == id))
                throw new BusinessRuleException("Stock from this purchase has been sold, so it can't be deleted.");
            if (await _context.PurchaseReturns.AnyAsync(r => r.PurchaseID == id))
                throw new BusinessRuleException("This purchase has a supplier return against it; delete the return first.");

            await _purchaseRepository.ExecuteNonQueryAsync("usp_ReverseDocument",
                new { SourceType = "Purchase", SourceID = id, UserID = deletedBy ?? "unknown" });

            foreach (var line in purchase.PurchaseDetails)
                await AdjustStockAsync(line.ProductID, -line.Quantity);

            _context.PurchaseDetails.RemoveRange(purchase.PurchaseDetails);
            _context.Purchases.Remove(purchase);

            await _context.SaveChangesAsync();
            return true;
        });

        public async Task<IEnumerable<Purchase>> GetAllAsync()
            => await _context.Purchases.AsNoTracking()
                             .OrderByDescending(p => p.PurchaseID)
                             .ToListAsync();

        public Task<Purchase?> GetByIdAsync(int id)
            => _purchaseRepository.GetByIdAsync("sp_GetPurchaseById", new { PurchaseID = id });

        /// <summary>
        /// Updates the purchase header only. Line items are not re-posted here, because
        /// changing them has to move stock and re-seed GRN balances.
        /// </summary>
        public async Task<int> UpdateAsync(Purchase purchase)
        {
            var existing = await _context.Purchases.FirstOrDefaultAsync(p => p.PurchaseID == purchase.PurchaseID);
            if (existing is null)
                return 0;

            existing.SupplierID = purchase.SupplierID;
            existing.PurchaseDate = purchase.PurchaseDate;
            existing.SupplierInvoiceNo = purchase.SupplierInvoiceNo;
            existing.Subtotal = purchase.Subtotal;
            existing.Discount = purchase.Discount;
            existing.VAT = purchase.VAT;
            existing.PaidAmount = purchase.PaidAmount;
            existing.Note = purchase.Note;

            await _context.SaveChangesAsync();
            return existing.PurchaseID;
        }

        public async Task<IEnumerable<PurchaseDto>> GetPurchaseBySupplierIdAsync(int id)
            => await _purchaseDtoRepository.GetAllAsync("sp_GetPurchaseInvoiceBySupplierID", new { SupplierID = id });
    }
}
