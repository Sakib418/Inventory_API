using System;
using InventoryAPI.Application.DTOs.Common;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventoryAPI.Application.Interfaces
{
    public interface IBrandService
    {
        Task<IEnumerable<Domain.Entities.Brand>> GetAllAsync();
        Task<PagedResult<Domain.Entities.Brand>> GetPagedAsync(PageRequest request);
        Task<Domain.Entities.Brand?> GetByIdAsync(int id);
        Task<int> AddAsync(Domain.Entities.Brand brand);
        Task<int> UpdateAsync(Domain.Entities.Brand brand);
        Task<bool> DeleteAsync(int id);

    }
}
