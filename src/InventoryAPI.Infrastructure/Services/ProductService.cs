using InventoryAPI.Domain.Common;
using InventoryAPI.Application.DTOs.Common;
using InventoryAPI.Application.Interfaces;
using InventoryAPI.Domain.Entities;
using InventoryAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace InventoryAPI.Infrastructure.Services
{
    public class ProductService : BaseService, IProductService
    {
        private readonly IStoredProcedureExecutor<Product> _repository;

        public ProductService(IStoredProcedureExecutor<Product> repository, InventoryDbContext context)
            : base(context)
        {
            _repository = repository;
        }

        public async Task<int> AddAsync(Product product)
        {
            product.ProductCode = await GenerateProductCodeAsync(product.CategoryID, product.BrandID);
            product.EnteredOn = BusinessClock.Now;

            // sp_AddProduct names the unit parameter @Unit, not @MeasureUnit.
            return await _repository.ExecuteScalarAsync("sp_AddProduct", new
            {
                product.ProductCode,
                product.ProductDescription,
                Unit = product.MeasureUnit,
                product.CategoryID,
                product.BrandID,
                product.SalePrice,
                product.ReorderLevel,
                product.Barcode,
                product.Size,
                product.Code,
                product.Model,
            });
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var existing = await _context.Products.FirstOrDefaultAsync(p => p.ProductID == id);
            if (existing is null)
                return false;

            _context.Products.Remove(existing);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<Product>> GetAllAsync()
            => await _context.Products.AsNoTracking().ToListAsync();

        /// <summary>
        /// A page of the product list, in the same shape (navigations not loaded) and ID order.
        /// Search matches description, product code, barcode, category name or brand name.
        /// </summary>
        public Task<PagedResult<Product>> GetPagedAsync(PageRequest request)
        {
            request = request.Normalize();
            var query = _context.Products.AsNoTracking();
            if (request.Search is { } s)
                query = query.Where(p =>
                    p.ProductDescription.Contains(s)
                    || p.ProductCode.Contains(s)
                    || p.Barcode!.Contains(s)
                    || p.Category!.CategoryName.Contains(s)
                    || p.Brand!.BrandName.Contains(s));
            return query.OrderBy(p => p.ProductID).ToPagedResultAsync(request);
        }

        public Task<Product?> GetByIdAsync(int id)
            => _context.Products.AsNoTracking().FirstOrDefaultAsync(p => p.ProductID == id);

        public Task<int> UpdateAsync(Product product)
            => _repository.ExecuteScalarAsync("sp_UpdateProduct", new
            {
                product.ProductID,
                product.ProductDescription,
                product.MeasureUnit,
                product.SalePrice,
                product.ReorderLevel,
                product.Size,
                product.Code,
                product.Model,
                UpdatedBy = (string?)null,
            });

        public async Task<string> GenerateProductCodeAsync(int categoryId, int brandId)
        {
            var category = await _context.Categories.FindAsync(categoryId);
            var brand = await _context.Brands.FindAsync(brandId);

            if (category is null || brand is null)
                throw new InvalidOperationException("Invalid Category or Brand ID");

            static string Prefix(string name) =>
                name.Length >= 2 ? name[..2].ToUpperInvariant()
                : name.Length > 0 ? name.ToUpperInvariant()
                : "XX";

            var prefix = $"{Prefix(category.CategoryName)}{Prefix(brand.BrandName)}";

            var lastProduct = await _context.Products
                .Where(p => p.ProductCode.StartsWith(prefix))
                .OrderByDescending(p => p.ProductCode)
                .FirstOrDefaultAsync();

            var nextNumber = 1;
            if (lastProduct is not null)
            {
                // Extract the trailing counter, e.g. RFFL00005 -> 5
                var match = Regex.Match(lastProduct.ProductCode, @"\d+$");
                if (match.Success)
                    nextNumber = int.Parse(match.Value) + 1;
            }

            return $"{prefix}{nextNumber:D5}";
        }
    }
}
