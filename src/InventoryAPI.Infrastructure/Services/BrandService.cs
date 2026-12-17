using InventoryAPI.Application.DTOs.Common;
using InventoryAPI.Application.Interfaces;
using InventoryAPI.Domain.Entities;
using InventoryAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InventoryAPI.Infrastructure.Services
{
    public class BrandService : BaseService, IBrandService
    {
        private readonly IStoredProcedureExecutor<Brand> _brandRepository;

        public BrandService(IStoredProcedureExecutor<Brand> brandRepository, InventoryDbContext context)
            : base(context)
        {
            _brandRepository = brandRepository;
        }

        public Task<int> AddAsync(Brand brand)
            => _brandRepository.ExecuteScalarAsync("sp_AddBrand", new { brand.BrandName, brand.CreatedBy });

        public async Task<bool> DeleteAsync(int id)
        {
            var existing = await _context.Brands.FirstOrDefaultAsync(b => b.BrandID == id);
            if (existing is null)
                return false;

            _context.Brands.Remove(existing);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<Brand>> GetAllAsync()
            => await _context.Brands.AsNoTracking().ToListAsync();

        /// <summary>A page of the brand list in ID order; search matches the brand name.</summary>
        public Task<PagedResult<Brand>> GetPagedAsync(PageRequest request)
        {
            request = request.Normalize();
            var query = _context.Brands.AsNoTracking();
            if (request.Search is { } s)
                query = query.Where(b => b.BrandName.Contains(s));
            return query.OrderBy(b => b.BrandID).ToPagedResultAsync(request);
        }

        public Task<Brand?> GetByIdAsync(int id)
            => _context.Brands.AsNoTracking().FirstOrDefaultAsync(b => b.BrandID == id);

        public async Task<int> UpdateAsync(Brand brand)
        {
            var existing = await _context.Brands.FirstOrDefaultAsync(b => b.BrandID == brand.BrandID);
            if (existing is null)
                return 0;

            existing.BrandName = brand.BrandName;

            await _context.SaveChangesAsync();
            return existing.BrandID;
        }
    }
}
