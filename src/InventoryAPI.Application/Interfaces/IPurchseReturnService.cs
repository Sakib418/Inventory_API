using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using InventoryAPI.Application.DTOs.Purchase;
using InventoryAPI.Domain.Entities;

namespace InventoryAPI.Application.Interfaces
{
    public interface IPurchseReturnService
    {
        Task<IEnumerable<PurchaseReturnDTO>> GetAllAsync();
        Task<IEnumerable<InvoiceWisePurchaseDetailDTO?>> GetInvoiceWisePurchaseDetailAsync(int id);
        Task<PurchaseReturnDTO?> GetByIdAsync(int id);
        Task<int> AddAsync(PurchaseReturn purchaseReturn);
        Task<int> UpdateAsync(PurchaseReturn purchaseReturn);
        /// <summary>Deletes a supplier return, restores its stock and batch, and reverses its ledger vouchers.</summary>
        Task<bool> DeleteAsync(int id, string? deletedBy);




    }
}
