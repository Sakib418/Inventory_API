using InventoryAPI.Domain.Entities;
using InventoryAPI.Application.DTOs.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventoryAPI.Application.Interfaces
{
    public interface ISupplierService
    {
        Task<IEnumerable<Supplier>> GetAllAsync();
        Task<PagedResult<Supplier>> GetPagedAsync(PageRequest request);
        Task<Supplier?> GetByIdAsync(int id);
        Task<int> AddAsync(Supplier supplier);
        Task<int> UpdateAsync(Supplier supplier);
        Task<bool> DeleteAsync(int id); 

    }
}
