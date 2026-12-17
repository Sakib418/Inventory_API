using InventoryAPI.Domain.Common;
using System;
using System.Collections.Generic;

namespace InventoryAPI.Domain.Entities
{
    /// <summary>Maps to table <c>Purchases</c>.</summary>
    public class Purchase
    {
        public int PurchaseID { get; set; }

        public int SupplierID { get; set; }

        public DateTime PurchaseDate { get; set; } = BusinessClock.Now;

        public string InvoiceNo { get; set; } = string.Empty;

        public string SupplierInvoiceNo { get; set; } = string.Empty;

        public decimal Subtotal { get; set; }

        public decimal Discount { get; set; }

        public decimal VAT { get; set; }

        /// <summary>Computed by the database as <c>(Subtotal - Discount) + VAT</c>.</summary>
        public decimal GrandTotal { get; private set; }

        public decimal PaidAmount { get; set; }

        /// <summary>
        /// Request input, not a column: the cash, bank or mobile-banking ledger (<c>GeneralLedger</c>)
        /// the <see cref="PaidAmount"/> was paid from. Required when <see cref="PaidAmount"/> is above
        /// zero; the Payment voucher records it.
        /// </summary>
        public int? PaymentLedgerID { get; set; }

        /// <summary>Computed by the database as <c>GrandTotal - PaidAmount</c>.</summary>
        public decimal DueAmount { get; private set; }

        public int? UserID { get; set; }

        public string? Note { get; set; }

        public Supplier? Supplier { get; set; }

        public ICollection<PurchaseDetail> PurchaseDetails { get; set; } = new List<PurchaseDetail>();
    }
}
