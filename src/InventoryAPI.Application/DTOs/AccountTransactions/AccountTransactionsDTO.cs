using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventoryAPI.Application.DTOs.AccountTransactions
{
    public class AccountTransactionsDTO
    {
        public int TransactionID { get; set; }   // Primary Key

        public DateTime TransDate { get; set; }  // Transaction Date

        public string VoucherNo { get; set; } = string.Empty;

        public string TransType { get; set; } = string.Empty;
        // Payment / Receive

        public string RefType { get; set; } = string.Empty;
        // Supplier / Customer / Expense / Sale / etc.

        public int? RefID { get; set; }
        // Reference to Supplier/Customer/etc. Nullable — a GL-only leg has no reference.

        public string PaymentMethod { get; set; } = string.Empty;
        // Cash / Bank / Mobile Banking

        //public int GeneralLedger { get; set; }
        // GL Ledger ID

        //public string? ChequeNo { get; set; }

        //public DateTime? ChequeDate { get; set; }

        public decimal Amount { get; set; }

        public string DrCrType { get; set; } = string.Empty;
        // Debit / Credit indicator

        public string? Description { get; set; }

        public string UserID { get; set; } = string.Empty;
        // AccountTransactions.UserID is nvarchar(200) — it holds an Identity user id, not an int.

        public DateTime CreatedDate { get; set; }
    }

    public class DailyCashInHand
    {
        public int LedgerID { get; set; }
        public string LedgerName { get; set; }
        public decimal OpeningCash { get; set; }
        public decimal CashReceived { get; set; }
        public decimal CashPaid { get; set; }
        public decimal ClosingCash { get; set; }
    }
}
