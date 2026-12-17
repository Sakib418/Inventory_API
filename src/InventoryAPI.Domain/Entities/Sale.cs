using InventoryAPI.Domain.Common;
using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace InventoryAPI.Domain.Entities
{
    /// <summary>Maps to table <c>Sales</c>.</summary>
    public class Sale
    {
        public int SaleID { get; set; }

        public string InvoiceNo { get; set; } = string.Empty;

        public int? CustomerID { get; set; }

        public DateTime SaleDate { get; set; } = BusinessClock.Now;

        public decimal Subtotal { get; set; }

        public decimal Discount { get; set; }

        public decimal VAT { get; set; }

        /// <summary>
        /// Request input, not a column: when sent, the server computes <see cref="VAT"/> as this
        /// percentage of (Subtotal - Discount) instead of trusting the amount.
        /// </summary>
        public decimal? VatPercent { get; set; }

        /// <summary>Computed by the database as <c>(Subtotal - Discount) + VAT</c>.</summary>
        public decimal GrandTotal { get; private set; }

        public decimal PaidAmount { get; set; }

        /// <summary>Computed by the database as <c>GrandTotal - PaidAmount</c>.</summary>
        public decimal DueAmount { get; private set; }

        /// <summary>
        /// Not accepted from (or returned to) API clients: the POS sends the user's Identity GUID
        /// here, which can never bind to this int column and used to reject every sale with a 400.
        /// The posting user is taken from the JWT and recorded on the ledger rows instead.
        /// </summary>
        [JsonIgnore]
        public int? UserID { get; set; }

        public int? PaymentLedgerID { get; set; }

        public string? ChequeNo { get; set; }

        public DateTime? ChequeDate { get; set; }

        public Customer? Customer { get; set; }

        public ICollection<SaleDetail> SaleDetails { get; set; } = new List<SaleDetail>();

        public ICollection<SalesWiseGRNDetail> SalesWiseGRNDetails { get; set; } = new List<SalesWiseGRNDetail>();
    }
}
