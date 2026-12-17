using InventoryAPI.Application.DTOs.Purchase;
using InventoryAPI.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventoryAPI.Application.Interfaces
{
    public interface IPurchaseService
    {
        Task<IEnumerable<Purchase>> GetAllAsync();
        Task<Purchase?> GetByIdAsync(int id);
        //Task<SupplierPurchaseInvoiceDto?> GetByIdAsync(int supplierID);
        /// <param name="postedBy">Id of the authenticated user, recorded on the ledger entries.</param>
        Task<int> AddAsync(Purchase purchase, string? postedBy = null);

        Task<int> UpdateAsync(Purchase purchase);
        /// <summary>Deletes a purchase nothing was sold or returned from, and reverses its ledger vouchers.</summary>
        Task<bool> DeleteAsync(int id, string? deletedBy);
        Task<IEnumerable<PurchaseDto?>> GetPurchaseBySupplierIdAsync(int id);

    }
}
