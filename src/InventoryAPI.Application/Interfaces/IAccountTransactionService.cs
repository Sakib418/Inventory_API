using InventoryAPI.Application.DTOs.AccountTransactions;
using InventoryAPI.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventoryAPI.Application.Interfaces
{
    public interface IAccountTransactionService
    {
        Task<IEnumerable<AccountTransactionsDTO>> GetAllAsync();
        Task<AccountTransaction?> GetByIdAsync(int id);
        Task<int> AddAsync(AccountTransaction accountTransaction);
        Task<int> UpdateAsync(AccountTransaction accountTransaction);
        Task<bool> DeleteAsync(int id);
        Task<IEnumerable<DailyCashInHand>> GetDailyCashInHand(DateTime? ReportDate);
    }
}
