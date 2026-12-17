using InventoryAPI.Domain.Common;
using System;
using System.Collections.Generic;

namespace InventoryAPI.Domain.Entities
{
    /// <summary>Maps to table <c>PurchaseReturns</c>.</summary>
    public class PurchaseReturn
    {
        public int PurchaseReturnID { get; set; }

        public int PurchaseID { get; set; }

        public string PurchaseReturnNo { get; set; } = string.Empty;

        public DateTime ReturnDate { get; set; } = BusinessClock.Now;

        public string? Reason { get; set; }

        public string? UserID { get; set; }

        public decimal? TotalReturnAmount { get; set; }

        public int? SupplierID { get; set; }

        public Purchase? Purchase { get; set; }

        public ICollection<PurchaseReturnDetail> PurchaseReturnDetails { get; set; } = new List<PurchaseReturnDetail>();
    }
}
