using InventoryAPI.Application.Interfaces;
using InventoryAPI.Domain.Entities;
using InventoryAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InventoryAPI.Infrastructure.Services
{
    public class CompanyService : BaseService, ICompanyService
    {
        public CompanyService(InventoryDbContext context) : base(context)
        {
        }

        public async Task<int> AddAsync(Company company)
        {
            _context.Companies.Add(company);
            await _context.SaveChangesAsync();
            return company.CompanyID;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var existing = await _context.Companies.FirstOrDefaultAsync(c => c.CompanyID == id);
            if (existing is null)
                return false;

            _context.Companies.Remove(existing);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<Company>> GetAllAsync()
            => await _context.Companies.AsNoTracking().ToListAsync();

        public Task<Company?> GetByIdAsync(int id)
            => _context.Companies.AsNoTracking().FirstOrDefaultAsync(c => c.CompanyID == id);

        public async Task<Company> UpdateAsync(Company company)
        {
            var existing = await _context.Companies.FirstOrDefaultAsync(c => c.CompanyID == company.CompanyID)
                ?? throw new InvalidOperationException($"Company {company.CompanyID} not found.");

            existing.CompanyName = company.CompanyName;
            existing.Phone = company.Phone;
            existing.Email = company.Email;
            existing.Address = company.Address;

            await _context.SaveChangesAsync();
            return existing;
        }
    }
}
