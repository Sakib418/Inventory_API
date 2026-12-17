using InventoryAPI.Application.Interfaces;
using InventoryAPI.Domain.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace InventoryAPI.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class QuotationController : ControllerBase
    {
        private readonly IQuotationService _quotationService;
        public QuotationController(IQuotationService quotationService)
        {
            _quotationService = quotationService;
        }

        [HttpPost("create")]
        public async Task<IActionResult> CreateQuotation([FromBody] QuotationHeader quotation)
        {
            // Business-rule failures (no lines, ...) become a 400 { error } in the middleware; the
            // old catch rethrew everything as a 500 carrying the full stack trace.
            var saved = await _quotationService.CreateAsync(quotation);
            return Ok(new { QuotationHeaderId = saved.QuotationHeaderID, saved.QuotationNo });
        }
    }
}
