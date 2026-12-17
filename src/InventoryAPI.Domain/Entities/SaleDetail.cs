namespace InventoryAPI.Domain.Entities
{
    /// <summary>Maps to table <c>SaleDetails</c>.</summary>
    public class SaleDetail
    {
        public int SaleDetailID { get; set; }

        public int SaleID { get; set; }

        public int ProductID { get; set; }

        public decimal Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        /// <summary>Line discount as a percentage (0-100) of Quantity * UnitPrice, as both POS screens send it.</summary>
        public decimal ItemDiscount { get; set; }

        /// <summary>Computed by the database as <c>Quantity * UnitPrice</c>.</summary>
        public decimal LineTotal { get; private set; }

        public Sale? Sale { get; set; }
    }
}
