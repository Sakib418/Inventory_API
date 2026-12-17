using InventoryAPI.Application.Interfaces;
using InventoryAPI.Domain.Entities;
using InventoryAPI.Infrastructure.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace InventoryAPI.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AdminController : ControllerBase
    {
        private readonly ICompanyService _companyService;
        public AdminController(ICompanyService companyService)
        {
            _companyService = companyService;
        }
        [HttpPost("companies")]
        public async Task<IActionResult> CreateCompany([FromBody] Company company)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            // Save and get new ID
            var newCompanyId = await _companyService.AddAsync(company);

            // Set the ID back to the object (optional, useful for returning full object)
            company.CompanyID = newCompanyId;

            return CreatedAtAction(
                nameof(GetCompany),            // Action to fetch the resource
                new { id = newCompanyId },     // Route values
                company                        // Response body contains the created object
            );
        }
        [HttpGet("companies/{id}")]
        public async Task<IActionResult> GetCompany(int id)
        {
            var company = await _companyService.GetByIdAsync(id);
            if (company == null) return NotFound();
            return Ok(company);
        }

        [HttpGet("companies")]
        public async Task<IActionResult> GetAllCompanies()
        {
            var companies = await _companyService.GetAllAsync();
            return Ok(companies);
        }



    }
}
