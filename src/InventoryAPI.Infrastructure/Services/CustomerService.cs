using InventoryAPI.Domain.Common;
using InventoryAPI.Application.DTOs.Common;
using InventoryAPI.Application.Interfaces;
using InventoryAPI.Domain.Entities;
using InventoryAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InventoryAPI.Infrastructure.Services
{
    public class CustomerService : BaseService, ICustomerService
    {
        public CustomerService(InventoryDbContext context) : base(context)
        {
        }

        public async Task<int> AddAsync(Customer customer)
        {
            customer.CreateAt ??= BusinessClock.Now;
            _context.Customers.Add(customer);
            await _context.SaveChangesAsync();
            return customer.CustomerID;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var existing = await _context.Customers.FirstOrDefaultAsync(c => c.CustomerID == id);
            if (existing is null)
                return false;

            _context.Customers.Remove(existing);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<Customer>> GetAllAsync()
        {
            var customers = await _context.Customers.AsNoTracking().ToListAsync();
            var balances = await LedgerBalancesAsync(null);
            foreach (var x in customers)
                x.OutstandingBalance = x.OpeningBalance + balances.GetValueOrDefault(x.CustomerID);
            return customers;
        }

        /// <summary>
        /// A page of the customer list in ID order, with the outstanding balance computed as in
        /// <see cref="GetAllAsync"/> for the page's rows only. Search matches name, phone or email.
        /// </summary>
        public async Task<PagedResult<Customer>> GetPagedAsync(PageRequest request)
        {
            request = request.Normalize();
            var query = _context.Customers.AsNoTracking();
            if (request.Search is { } s)
                query = query.Where(c => c.CustomerName.Contains(s) || c.Phone!.Contains(s) || c.Email!.Contains(s));

            var page = await query.OrderBy(c => c.CustomerID).ToPagedResultAsync(request);
            var balances = await LedgerBalancesAsync(page.Items.Select(c => c.CustomerID).ToList());
            foreach (var x in page.Items)
                x.OutstandingBalance = x.OpeningBalance + balances.GetValueOrDefault(x.CustomerID);
            return page;
        }

        public async Task<Customer?> GetByIdAsync(int id)
        {
            var x = await _context.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.CustomerID == id);
            if (x is not null)
                x.OutstandingBalance = x.OpeningBalance + (await LedgerBalancesAsync([id])).GetValueOrDefault(id);
            return x;
        }

        /// <summary>
        /// What is outstanding, from the ledger: the customer owes us: debits (sales) less credits (payments, returns).
        /// The stored OutstandingBalance column is never maintained by the posting procedures, so
        /// it is always replaced by this figure (plus the opening balance) on the way out.
        /// </summary>
        /// <param name="ids">Only these customers; <c>null</c> for all.</param>
        private async Task<Dictionary<int, decimal>> LedgerBalancesAsync(IReadOnlyCollection<int>? ids)
        {
            var legs = _context.AccountTransactions.AsNoTracking()
                .Where(t => t.RefType == "Customer" && t.RefID != null);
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
                    Balance = g.Sum(t => t.DrCrType == "Dr" ? t.Amount : -t.Amount),
                })
                .ToDictionaryAsync(x => x.Id, x => x.Balance);
        }

        public async Task<int> UpdateAsync(Customer customer)
        {
            var existing = await _context.Customers.FirstOrDefaultAsync(c => c.CustomerID == customer.CustomerID);
            if (existing is null)
                return 0;

            existing.CustomerName = customer.CustomerName;
            existing.Phone = customer.Phone;
            existing.Email = customer.Email;
            existing.Address = customer.Address;
            existing.OpeningBalance = customer.OpeningBalance;
            // OutstandingBalance is derived from the ledger on read; a client value is ignored.
            existing.CreditLimit = customer.CreditLimit;
            existing.CreditPeriod = customer.CreditPeriod;
            // CreatedBy/CreateAt are audit fields owned by the original record; leave them untouched.

            await _context.SaveChangesAsync();
            return existing.CustomerID;
        }
    }
}
