using InventoryAPI.Application.DTOs.Purchase;
using InventoryAPI.Application.DTOs.Sales;
using InventoryAPI.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventoryAPI.Application.Interfaces
{
    public interface ISalesService
    {
        Task<IEnumerable<SalesDTO>> GetAllAsync();
        Task<SalesDTO?> GetByIdAsync(int id);
        /// <param name="postedBy">Id of the authenticated user, recorded on the ledger entries.</param>
        Task<int> AddAsync(Sale sales, string? postedBy = null);
        Task<int> UpdateAsync(Sale sales);
        /// <summary>Deletes a sale, puts its stock back and reverses its ledger vouchers.</summary>
        Task<bool> DeleteAsync(int id, string? deletedBy);


        Task<IEnumerable<ItemWiseGRN>> GetPurchaseByItemId(int id);
    }
}
