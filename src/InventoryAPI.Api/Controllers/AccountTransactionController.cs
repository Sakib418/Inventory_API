using InventoryAPI.Application.Interfaces;
using InventoryAPI.Domain.Entities;
using InventoryAPI.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace InventoryAPI.Api.Controllers
{
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [Route("api/[controller]")]
    [ApiController]
    public class AccountTransactionController : ControllerBase
    {
        private readonly IAccountTransactionService _accountTransactionService;
        private readonly IReferenceTypeService _referenceTypeService;
        private readonly IPaymentLedgerService _paymentLedgerService;

        private readonly UserManager<ApplicationUser> _user;


        public AccountTransactionController(IAccountTransactionService accountTransactionService, IReferenceTypeService referenceTypeService, IPaymentLedgerService paymentLedgerService, UserManager<ApplicationUser> user)
        {
            _accountTransactionService = accountTransactionService;
            _referenceTypeService = referenceTypeService;
            _paymentLedgerService = paymentLedgerService;
            _user = user;
        }

        [HttpGet("accountTransaction")]
        public async Task<IActionResult> GetAllAccountTransactions()
        {
            var accountTransactions = await _accountTransactionService.GetAllAsync();
            return Ok(accountTransactions);
        }

        
        [HttpPost("accountTransaction")]
        public async Task<IActionResult> CreateAccountTransaction([FromBody] AccountTransaction accountTransaction)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);
            accountTransaction.UserID = _user.GetUserId(User);
            // Save and get new ID
            int newAccountTransactionId = await _accountTransactionService.AddAsync(accountTransaction);
            //return Ok(category);
            //Set the ID back to the object(optional, useful for returning full object)
            accountTransaction.TransactionID = newAccountTransactionId;
            return CreatedAtAction(nameof(GetAllAccountTransactions), new { id = accountTransaction.TransactionID }, accountTransaction);
        }

        [HttpGet("referenceType")]
        public async Task<IActionResult> GetAllReferenceTypes()
        {
            var referenceTypes = await _referenceTypeService.GetAllAsync();
            return Ok(referenceTypes);
        }

        [HttpGet("paymentLedger")]
        public async Task<IActionResult> GetAllPaymentLedgers()
        {
            var paymentLedgers = await _paymentLedgerService.GetAllAsync();
            return Ok(paymentLedgers);
        }

        /// <summary>
        /// Only the ledgers a payment can go through (cash, bank, mobile banking), for "Paid into" /
        /// "Paid from" pickers. <c>paymentLedger</c> returns the whole chart of accounts, including
        /// expense ledgers such as Shop Rent, which a sale or purchase refuses as a payment ledger.
        /// </summary>
        [HttpGet("paymentLedger/cash-bank")]
        public async Task<IActionResult> GetCashAndBankLedgers()
            => Ok(await _paymentLedgerService.GetCashAndBankAsync());


        [HttpGet("daily-cash")]
        public async Task<IActionResult> GetDailyCashInHand(DateTime? ReportDate)
        {
            var paymentLedgers = await _accountTransactionService.GetDailyCashInHand(ReportDate);
            return Ok(paymentLedgers);
        }


        


    }
}
