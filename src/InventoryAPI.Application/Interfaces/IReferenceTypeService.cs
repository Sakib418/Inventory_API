using InventoryAPI.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventoryAPI.Application.Interfaces
{
    public interface IReferenceTypeService
    {
        Task<IEnumerable<ReferenceType>> GetAllAsync();

        Task<ReferenceType?> GetByIdAsync(int id);
        Task<int> AddAsync(ReferenceType referenceType);
        Task<int> UpdateAsync(ReferenceType referenceType);
        Task<bool> DeleteAsync(int id);


    }
}
