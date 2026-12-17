namespace InventoryAPI.Domain.Entities
{
    /// <summary>Maps to table <c>SalesReturnDetails</c>.</summary>
    public class SalesReturnDetail
    {
        public int SRDetailID { get; set; }

        public int SalesReturnID { get; set; }

        public int ProductID { get; set; }

        public decimal Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        /// <summary>Computed by the database as <c>Quantity * UnitPrice</c>.</summary>
        public decimal Subtotal { get; private set; }

        public int? PurchaseID { get; set; }

        /// <summary>The GRN (purchase) the returned stock is credited back to.</summary>
        /// <summary>
        /// The purchase batch (PurchaseID) the returned units go back to; NULL for sales recorded
        /// before batch allocation existed.
        /// </summary>
        public int? GRNID { get; set; }

        public int? SalesDetailID { get; set; }

        public SalesReturn? SalesReturn { get; set; }
    }
}
