using InventoryAPI.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventoryAPI.Application.Interfaces
{
    public interface IPaymentLedgerService
    {
        Task<IEnumerable<GeneralLedger>> GetAllAsync();

        /// <summary>
        /// Ledgers money can be received into or paid from: cash, bank and mobile banking
        /// (LedgerType 'Asset'). Sales and purchases refuse any other ledger for a payment.
        /// </summary>
        Task<IEnumerable<GeneralLedger>> GetCashAndBankAsync();
        Task<GeneralLedger?> GetByIdAsync(int id);
        Task<int> AddAsync(GeneralLedger paymentLedger);
        Task<int> UpdateAsync(GeneralLedger paymentLedger);
        Task<bool> DeleteAsync(int id);
    }
}
