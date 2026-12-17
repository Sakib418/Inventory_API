using InventoryAPI.Domain.Entities;
using InventoryAPI.Application.DTOs.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventoryAPI.Application.Interfaces
{
    public interface ICategoryService
    {
        Task<IEnumerable<Category>> GetAllAsync();
        Task<PagedResult<Category>> GetPagedAsync(PageRequest request);
        Task<Category?> GetByIdAsync(int id);
        Task<int> AddAsync(Category category);
        Task<int> UpdateAsync(Category category);
        Task<bool> DeleteAsync(int id);
    }
}
