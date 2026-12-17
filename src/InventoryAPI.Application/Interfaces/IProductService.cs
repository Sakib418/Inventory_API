using InventoryAPI.Application.DTOs.Product;
using InventoryAPI.Application.DTOs.Common;
using InventoryAPI.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventoryAPI.Application.Interfaces
{
    public interface IProductService
    {
        Task<IEnumerable<Product>> GetAllAsync();
        Task<PagedResult<Product>> GetPagedAsync(PageRequest request);
        Task<Product?> GetByIdAsync(int id);
        Task<int> AddAsync(Product products);
        Task<int> UpdateAsync(Product products);
        Task<bool> DeleteAsync(int id);
        Task<string> GenerateProductCodeAsync(int categoryId, int brandId);
    }
}
