namespace InventoryAPI.Domain.Entities
{
    /// <summary>Maps to table <c>PurchaseDetails</c>.</summary>
    public class PurchaseDetail
    {
        public int PurchaseDetailID { get; set; }

        public int PurchaseID { get; set; }

        public int ProductID { get; set; }

        public decimal Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        /// <summary>Computed by the database as <c>Quantity * UnitPrice</c>.</summary>
        public decimal LineTotal { get; private set; }

        /// <summary>
        /// Quantity of this GRN line still available to sell. Seeded to <c>Quantity</c> by
        /// <c>sp_AddPurchaseItem</c> and drawn down as sales allocate against it.
        /// </summary>
        public decimal BalanceQty { get; set; }

        public Purchase? Purchase { get; set; }

        public Product? Product { get; set; }
    }
}
