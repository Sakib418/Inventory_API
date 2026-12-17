using InventoryAPI.Application.Interfaces;
using InventoryAPI.Domain.Entities;
using InventoryAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InventoryAPI.Infrastructure.Services
{
    public class ReferenceTypeService : BaseService, IReferenceTypeService
    {
        private readonly IStoredProcedureExecutor<ReferenceType> _repository;

        public ReferenceTypeService(IStoredProcedureExecutor<ReferenceType> repository, InventoryDbContext context)
            : base(context)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<ReferenceType>> GetAllAsync()
            => await _repository.GetAllAsync("sp_GetAllReferenceTypes");

        public Task<ReferenceType?> GetByIdAsync(int id)
            => _context.ReferenceTypes.AsNoTracking().FirstOrDefaultAsync(r => r.RefTypeID == id);

        public async Task<int> AddAsync(ReferenceType referenceType)
        {
            // RefTypeID is assigned by the caller — the column is not an identity.
            _context.ReferenceTypes.Add(referenceType);
            await _context.SaveChangesAsync();
            return referenceType.RefTypeID;
        }

        public async Task<int> UpdateAsync(ReferenceType referenceType)
        {
            var existing = await _context.ReferenceTypes.FirstOrDefaultAsync(r => r.RefTypeID == referenceType.RefTypeID);
            if (existing is null)
                return 0;

            existing.RefTypeName = referenceType.RefTypeName;

            await _context.SaveChangesAsync();
            return existing.RefTypeID;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var existing = await _context.ReferenceTypes.FirstOrDefaultAsync(r => r.RefTypeID == id);
            if (existing is null)
                return false;

            _context.ReferenceTypes.Remove(existing);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
