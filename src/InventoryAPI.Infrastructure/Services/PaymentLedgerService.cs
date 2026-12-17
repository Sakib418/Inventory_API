using InventoryAPI.Application.Interfaces;
using InventoryAPI.Domain.Entities;
using InventoryAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InventoryAPI.Infrastructure.Services
{
    /// <summary>
    /// Chart-of-accounts maintenance. Reads go through <c>sp_GetAllPaymentLedgers</c>, which
    /// exists; the write operations are plain EF against <c>GeneralLedger</c>.
    /// </summary>
    public class PaymentLedgerService : BaseService, IPaymentLedgerService
    {
        private readonly IStoredProcedureExecutor<GeneralLedger> _repository;

        public PaymentLedgerService(IStoredProcedureExecutor<GeneralLedger> repository, InventoryDbContext context)
            : base(context)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<GeneralLedger>> GetCashAndBankAsync()
            => await _context.GeneralLedgers.AsNoTracking()
                .Where(l => l.LedgerType == "Asset")
                .OrderBy(l => l.LedgerName)
                .ToListAsync();

        public async Task<IEnumerable<GeneralLedger>> GetAllAsync()
            => await _repository.GetAllAsync("sp_GetAllPaymentLedgers");

        public Task<GeneralLedger?> GetByIdAsync(int id)
            => _context.GeneralLedgers.AsNoTracking().FirstOrDefaultAsync(l => l.LedgerID == id);

        public async Task<int> AddAsync(GeneralLedger ledger)
        {
            _context.GeneralLedgers.Add(ledger);
            await _context.SaveChangesAsync();
            return ledger.LedgerID;
        }

        public async Task<int> UpdateAsync(GeneralLedger ledger)
        {
            var existing = await _context.GeneralLedgers.FirstOrDefaultAsync(l => l.LedgerID == ledger.LedgerID);
            if (existing is null)
                return 0;

            existing.LedgerName = ledger.LedgerName;
            existing.LedgerType = ledger.LedgerType;
            existing.OpeningBalance = ledger.OpeningBalance;

            await _context.SaveChangesAsync();
            return existing.LedgerID;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var existing = await _context.GeneralLedgers.FirstOrDefaultAsync(l => l.LedgerID == id);
            if (existing is null)
                return false;

            _context.GeneralLedgers.Remove(existing);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
