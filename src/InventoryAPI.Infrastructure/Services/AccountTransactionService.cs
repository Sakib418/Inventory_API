using InventoryAPI.Application.DTOs.AccountTransactions;
using InventoryAPI.Application.Interfaces;
using InventoryAPI.Domain.Entities;
using InventoryAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InventoryAPI.Infrastructure.Services
{
    public class AccountTransactionService : BaseService, IAccountTransactionService
    {
        private readonly IStoredProcedureExecutor<AccountTransaction> _repository;
        private readonly IStoredProcedureExecutor<AccountTransactionsDTO> _transactionDtoRepository;
        private readonly IStoredProcedureExecutor<DailyCashInHand> _dailyCashInHand;

        public AccountTransactionService(
            IStoredProcedureExecutor<AccountTransaction> repository,
            IStoredProcedureExecutor<AccountTransactionsDTO> transactionDtoRepository,
            IStoredProcedureExecutor<DailyCashInHand> dailyCashInHand,
            InventoryDbContext context) : base(context)
        {
            _repository = repository;
            _transactionDtoRepository = transactionDtoRepository;
            _dailyCashInHand = dailyCashInHand;
        }

        /// <summary>
        /// Posts a transaction. The procedure allocates the voucher number and writes the
        /// contra leg derived from <see cref="AccountTransaction.OtherLedgerID"/>.
        /// </summary>
        public Task<int> AddAsync(AccountTransaction transaction)
            => _repository.ExecuteScalarAsync("usp_InsertAccountTransaction_Fix", new
            {
                transaction.TransDate,
                transaction.TransType,
                transaction.RefType,
                transaction.RefID,
                transaction.PaymentMethod,
                transaction.PaymentLedger,
                transaction.Amount,
                transaction.OtherLedgerID,
                transaction.Description,
                transaction.UserID,
                transaction.ChequeNo,
                transaction.ChequeDate,
            });

        public async Task<bool> DeleteAsync(int id)
        {
            var existing = await _context.AccountTransactions.FirstOrDefaultAsync(t => t.TransactionID == id);
            if (existing is null)
                return false;

            _context.AccountTransactions.Remove(existing);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<AccountTransactionsDTO>> GetAllAsync()
            => await _transactionDtoRepository.GetAllAsync("sp_GetAllAccountTransactions");

        public Task<AccountTransaction?> GetByIdAsync(int id)
            => _context.AccountTransactions.AsNoTracking().FirstOrDefaultAsync(t => t.TransactionID == id);

        public async Task<int> UpdateAsync(AccountTransaction transaction)
        {
            var existing = await _context.AccountTransactions
                .FirstOrDefaultAsync(t => t.TransactionID == transaction.TransactionID);
            if (existing is null)
                return 0;

            existing.TransDate = transaction.TransDate;
            existing.TransType = transaction.TransType;
            existing.RefType = transaction.RefType;
            existing.RefID = transaction.RefID;
            existing.PaymentMethod = transaction.PaymentMethod;
            existing.PaymentLedger = transaction.PaymentLedger;
            existing.ChequeNo = transaction.ChequeNo;
            existing.ChequeDate = transaction.ChequeDate;
            existing.Amount = transaction.Amount;
            existing.Description = transaction.Description;
            // VoucherNo, DrCrType, UserID and CreatedDate are set when the voucher is posted.

            await _context.SaveChangesAsync();
            return existing.TransactionID;
        }

        public async Task<IEnumerable<DailyCashInHand?>> GetDailyCashInHand(DateTime? ReportDate)
            => await _dailyCashInHand.GetAllAsync("usp_DailyCashInHand", new { ReportDate });
    }
}
