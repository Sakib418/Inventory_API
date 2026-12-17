using InventoryAPI.Api.Security;
using InventoryAPI.Application.DTOs.Purchase;
using InventoryAPI.Application.Interfaces;
using InventoryAPI.Domain.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;

namespace InventoryAPI.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PurchaseController : ControllerBase
    {
        private readonly IPurchaseService _purchaseService;
        private readonly IPurchseReturnService _purchaseReturnService;
        public PurchaseController(IPurchaseService purchaseService, IPurchseReturnService purchaseReturnService)
        {
            _purchaseService = purchaseService;
            _purchaseReturnService = purchaseReturnService;
        }
        [HttpPost("purchase")]
        public async Task<IActionResult> CreatePurchase([FromBody] Purchase purchase)
        {
            // Header + lines are posted atomically by the service.
            var purchaseId = await _purchaseService.AddAsync(purchase, User.FindFirstValue(ClaimTypes.NameIdentifier));
            return Ok(purchaseId);
        }
        [HttpGet("purchase/{id}")]
        public async Task<IActionResult> GetPurchaseById(int id)
        {
            var result = await _purchaseService.GetByIdAsync(id);
            return Ok(result);
        }
        [HttpGet("purchase")]
        public async Task<IActionResult> GetAllPurchases()
        {
            var result = await _purchaseService.GetAllAsync();
            return Ok(result);
        }

        [HttpGet("purchase/invoice/{supplierId}")]
        public async Task<IActionResult> GetPurchaseInvoiceBySupplierId(int supplierId)
        {
            var result = await _purchaseService.GetPurchaseBySupplierIdAsync(supplierId);
            if (result == null)
            {
                return NotFound();
            }
            return Ok(result);
        }


        //[HttpPut("{id}")]
        //public async Task<IActionResult> UpdatePurchase(int id, [FromBody] PurchaseDto purchaseDto)
        //{
        //    var result = await _purchaseService.UpdatePurchaseAsync(id, purchaseDto);
        //    if (result.IsSuccess)
        //    {
        //        return Ok(result.Data);
        //    }
        //    return BadRequest(result.ErrorMessage);
        //}
        /// <summary>
        /// Deletes a purchase nothing was sold or returned from: stock comes off and its ledger
        /// vouchers are reversed on their original dates. Admin only.
        /// </summary>
        [HttpDelete("purchase/{id}")]
        [AdminOnly]
        public async Task<IActionResult> DeletePurchase(int id)
            => await _purchaseService.DeleteAsync(id, User.FindFirstValue(ClaimTypes.NameIdentifier))
                ? NoContent() : NotFound();

        /// <summary>Deletes a supplier return and reverses its ledger voucher. Admin only.</summary>
        [HttpDelete("purchasereturn/{id}")]
        [AdminOnly]
        public async Task<IActionResult> DeletePurchaseReturn(int id)
            => await _purchaseReturnService.DeleteAsync(id, User.FindFirstValue(ClaimTypes.NameIdentifier))
                ? NoContent() : NotFound();

        // Purchase Return Endpoints

        [HttpPost("purchasereturn")]
        public async Task<IActionResult> CreatePurchaseReturn([FromBody] PurchaseReturn purchaseReturn)
        {
            var purchaseReturnId = await _purchaseReturnService.AddAsync(purchaseReturn);
            return CreatedAtAction(
                nameof(GetPurchaseReturnById),            // Action to fetch the resource
            new { id = purchaseReturnId },     // Route values
                purchaseReturn                        // Response body contains the created object
            );
        }
        [HttpGet("purchasereturn/{id}")]
        public async Task<IActionResult> GetPurchaseReturnById(int id)
        {
            var result = await _purchaseReturnService.GetByIdAsync(id);
            return Ok(result);
        }
        [HttpGet("purchasereturn")]
        public async Task<IActionResult> GetAllPurchaseReturns()
        {
            var result = await _purchaseReturnService.GetAllAsync();
            return Ok(result);
        }

        [HttpGet("purchasereturn/invoiceDetails/{invoiceID}")]
        public async Task<IActionResult> GetPurchaseReturnByInvoiceId(int invoiceID)
        {
            var result = await _purchaseReturnService.GetInvoiceWisePurchaseDetailAsync(invoiceID);
            if (result == null)
            {
                return NotFound();
            }
            return Ok(result);

        }

    }
}
