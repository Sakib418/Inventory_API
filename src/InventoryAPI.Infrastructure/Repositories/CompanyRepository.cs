using InventoryAPI.Application.Interfaces;
using InventoryAPI.Domain.Entities;
using InventoryAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventoryAPI.Infrastructure.Repositories
{
    public class CompanyRepository: ICompanyRepository
    {
        private readonly InventoryDbContext _context;
        public CompanyRepository(InventoryDbContext context)
        {
            _context = context;
        }
        // Implement repository methods here
        public async Task<IEnumerable<Company>> GetAllAsync()
        {
            return await _context.Companies.ToListAsync();
        }
        public async Task<Company?> GetByIdAsync(int id)
        {
            return await _context.Companies.FindAsync(id);
        }
        public async Task<Company> AddAsync(Company company)
        {
            var result = await _context.Companies.AddAsync(company);
            await _context.SaveChangesAsync();
            return result.Entity;
        }
        public async Task<Company> UpdateAsync(Company company)
        {
            var existingCompany = await _context.Companies.FindAsync(company.CompanyID);
            if (existingCompany == null)
            {
                throw new Exception("Company not found");
            }
            existingCompany.CompanyName = company.CompanyName;
            existingCompany.Phone = company.Phone;
            existingCompany.Email = company.Email;
            existingCompany.Address = company.Address;
            _context.Companies.Update(existingCompany);
            await _context.SaveChangesAsync();
            return existingCompany;
        }
        public async Task<bool> DeleteAsync(int id)
        {
            var existingCompany = await _context.Companies.FindAsync(id);
            if (existingCompany == null)
            {
                return false;
            }
            _context.Companies.Remove(existingCompany);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
