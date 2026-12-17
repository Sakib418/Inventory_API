namespace InventoryAPI.Domain.Entities
{
    /// <summary>Maps to table <c>PurchaseReturnDetails</c>.</summary>
    public class PurchaseReturnDetail
    {
        public int PRDetailID { get; set; }

        public int PurchaseReturnID { get; set; }

        public int ProductID { get; set; }

        public decimal Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        /// <summary>Computed by the database as <c>Quantity * UnitPrice</c>.</summary>
        public decimal Subtotal { get; private set; }

        public int? PurchaseID { get; set; }

        public int? PurchaseDetailID { get; set; }

        public PurchaseReturn? PurchaseReturn { get; set; }
    }
}
