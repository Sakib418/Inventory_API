using InventoryAPI.Domain.Common;
using System;
using System.Collections.Generic;

namespace InventoryAPI.Domain.Entities
{
    /// <summary>Maps to table <c>SalesReturns</c>.</summary>
    public class SalesReturn
    {
        public int SalesReturnID { get; set; }

        public int SaleID { get; set; }

        public string SalesReturnNo { get; set; } = string.Empty;

        public DateTime ReturnDate { get; set; } = BusinessClock.Now;

        public string? Reason { get; set; }

        public string? UserID { get; set; }

        public decimal? TotalReturnAmount { get; set; }

        public int? CustomerID { get; set; }

        public Sale? Sale { get; set; }

        public ICollection<SalesReturnDetail> SalesReturnDetails { get; set; } = new List<SalesReturnDetail>();
    }
}
