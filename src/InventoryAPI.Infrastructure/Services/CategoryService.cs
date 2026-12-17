using InventoryAPI.Application.DTOs.Common;
using InventoryAPI.Application.Interfaces;
using InventoryAPI.Domain.Entities;
using InventoryAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InventoryAPI.Infrastructure.Services
{
    public class CategoryService : BaseService, ICategoryService
    {
        private readonly IStoredProcedureExecutor<Category> _categoryRepository;

        public CategoryService(IStoredProcedureExecutor<Category> categoryRepository, InventoryDbContext context)
            : base(context)
        {
            _categoryRepository = categoryRepository;
        }

        public Task<int> AddAsync(Category category)
            => _categoryRepository.ExecuteScalarAsync("sp_AddCategory", new { category.CategoryName, category.CreatedBy });

        // sp_DeleteCategory / sp_UpdateCategory also write the CategoryHistory audit trail,
        // so both stay on the stored-procedure path.
        public async Task<bool> DeleteAsync(int id)
        {
            var result = await _categoryRepository.ExecuteScalarAsync(
                "sp_DeleteCategory", new { CategoryID = id, CreatedBy = 0 });
            return result > 0;
        }

        public async Task<IEnumerable<Category>> GetAllAsync()
            => await _context.Categories.AsNoTracking().ToListAsync();

        /// <summary>A page of the category list in ID order; search matches the category name.</summary>
        public Task<PagedResult<Category>> GetPagedAsync(PageRequest request)
        {
            request = request.Normalize();
            var query = _context.Categories.AsNoTracking();
            if (request.Search is { } s)
                query = query.Where(c => c.CategoryName.Contains(s));
            return query.OrderBy(c => c.CategoryID).ToPagedResultAsync(request);
        }

        public Task<Category?> GetByIdAsync(int id)
            => _context.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.CategoryID == id);

        public Task<int> UpdateAsync(Category category)
            => _categoryRepository.ExecuteScalarAsync(
                "sp_UpdateCategory", new { category.CategoryID, category.CategoryName, category.UpdatedBy });
    }
}
