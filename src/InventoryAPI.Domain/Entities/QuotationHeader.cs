using InventoryAPI.Domain.Common;
using System;
using System.Collections.Generic;

namespace InventoryAPI.Domain.Entities
{
    /// <summary>Maps to table <c>QuotationHeader</c>.</summary>
    public class QuotationHeader
    {
        public int QuotationHeaderID { get; set; }

        public string QuotationNo { get; set; } = string.Empty;

        public int CustomerID { get; set; }

        public DateTime QuotationDate { get; set; } = BusinessClock.Now;

        public decimal TotalAmount { get; set; }

        public decimal VatPercent { get; set; }

        public decimal GrandTotal { get; set; }

        public string? UserID { get; set; }

        public bool IsSendMail { get; set; }

        public string? Email { get; set; }

        public ICollection<QuotationDetail> QuotationDetails { get; set; } = new List<QuotationDetail>();
    }
}
