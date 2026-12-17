using System;

namespace InventoryAPI.Domain.Entities
{
    /// <summary>Maps to table <c>AccountTransactions</c>.</summary>
    public class AccountTransaction
    {
        public int TransactionID { get; set; }

        public DateTime TransDate { get; set; }

        public string VoucherNo { get; set; } = string.Empty;

        /// <summary>Payment / Receive.</summary>
        public string TransType { get; set; } = string.Empty;

        /// <summary>Supplier / Customer / Expense / Other Income / Asset.</summary>
        public string RefType { get; set; } = string.Empty;

        public int? RefID { get; set; }

        /// <summary>Cash / Bank / Mobile Banking.</summary>
        public string PaymentMethod { get; set; } = string.Empty;

        /// <summary>The <see cref="GeneralLedger"/> account money moved through.</summary>
        public int? PaymentLedger { get; set; }

        public string? ChequeNo { get; set; }

        public DateTime? ChequeDate { get; set; }

        public decimal Amount { get; set; }

        /// <summary>Dr / Cr.</summary>
        public string DrCrType { get; set; } = string.Empty;

        public string? Description { get; set; }

        public string UserID { get; set; } = string.Empty;

        public DateTime CreatedDate { get; set; }

        /// <summary>
        /// Contra account for the posting. Not stored on this row — it is a parameter of
        /// <c>usp_InsertAccountTransaction_Fix</c>, which derives the second leg from it.
        /// </summary>
        public int OtherLedgerID { get; set; }
    }
}
