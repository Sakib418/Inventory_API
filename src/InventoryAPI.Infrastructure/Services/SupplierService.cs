using InventoryAPI.Domain.Common;
using InventoryAPI.Application.DTOs.Common;
using InventoryAPI.Application.Interfaces;
using InventoryAPI.Domain.Entities;
using InventoryAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InventoryAPI.Infrastructure.Services
{
    public class SupplierService : BaseService, ISupplierService
    {
        public SupplierService(InventoryDbContext context) : base(context)
        {
        }

        public async Task<int> AddAsync(Supplier supplier)
        {
            supplier.CreateAt ??= BusinessClock.Now;
            _context.Suppliers.Add(supplier);
            await _context.SaveChangesAsync();
            return supplier.SupplierID;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var existing = await _context.Suppliers.FirstOrDefaultAsync(s => s.SupplierID == id);
            if (existing is null)
                return false;

            _context.Suppliers.Remove(existing);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<Supplier>> GetAllAsync()
        {
            var suppliers = await _context.Suppliers.AsNoTracking().ToListAsync();
            var balances = await LedgerBalancesAsync(null);
            foreach (var x in suppliers)
                x.OutstandingBalance = x.OpeningBalance + balances.GetValueOrDefault(x.SupplierID);
            return suppliers;
        }

        /// <summary>
        /// A page of the supplier list in ID order, with the outstanding balance computed as in
        /// <see cref="GetAllAsync"/> for the page's rows only. Search matches name, phone or email.
        /// </summary>
        public async Task<PagedResult<Supplier>> GetPagedAsync(PageRequest request)
        {
            request = request.Normalize();
            var query = _context.Suppliers.AsNoTracking();
            if (request.Search is { } s)
                query = query.Where(x => x.SupplierName.Contains(s) || x.Phone!.Contains(s) || x.Email!.Contains(s));

            var page = await query.OrderBy(x => x.SupplierID).ToPagedResultAsync(request);
            var balances = await LedgerBalancesAsync(page.Items.Select(x => x.SupplierID).ToList());
            foreach (var x in page.Items)
                x.OutstandingBalance = x.OpeningBalance + balances.GetValueOrDefault(x.SupplierID);
            return page;
        }

        public async Task<Supplier?> GetByIdAsync(int id)
        {
            var x = await _context.Suppliers.AsNoTracking().FirstOrDefaultAsync(c => c.SupplierID == id);
            if (x is not null)
                x.OutstandingBalance = x.OpeningBalance + (await LedgerBalancesAsync([id])).GetValueOrDefault(id);
            return x;
        }

        /// <summary>
        /// What is outstanding, from the ledger: the we owe the supplier: credits (purchases) less debits (payments, returns).
        /// The stored OutstandingBalance column is never maintained by the posting procedures, so
        /// it is always replaced by this figure (plus the opening balance) on the way out.
        /// </summary>
        /// <param name="ids">Only these suppliers; <c>null</c> for all.</param>
        private async Task<Dictionary<int, decimal>> LedgerBalancesAsync(IReadOnlyCollection<int>? ids)
        {
            var legs = _context.AccountTransactions.AsNoTracking()
                .Where(t => t.RefType == "Supplier" && t.RefID != null);
            if (ids is not null)
            {
                if (ids.Count == 0)
                    return new Dictionary<int, decimal>();
                legs = legs.Where(t => ids.Contains(t.RefID!.Value));
            }

            return await legs
                .GroupBy(t => t.RefID!.Value)
                .Select(g => new
                {
                    Id = g.Key,
                    Balance = g.Sum(t => t.DrCrType == "Cr" ? t.Amount : -t.Amount),
                })
                .ToDictionaryAsync(x => x.Id, x => x.Balance);
        }

        public async Task<int> UpdateAsync(Supplier supplier)
        {
            var existing = await _context.Suppliers.FirstOrDefaultAsync(s => s.SupplierID == supplier.SupplierID);
            if (existing is null)
                return 0;

            existing.SupplierName = supplier.SupplierName;
            existing.Phone = supplier.Phone;
            existing.Email = supplier.Email;
            existing.Address = supplier.Address;
            existing.OpeningBalance = supplier.OpeningBalance;
            // OutstandingBalance is derived from the ledger on read; a client value is ignored.
            // CreatedBy/CreateAt are audit fields owned by the original record; leave them untouched.

            await _context.SaveChangesAsync();
            return existing.SupplierID;
        }
    }
}
