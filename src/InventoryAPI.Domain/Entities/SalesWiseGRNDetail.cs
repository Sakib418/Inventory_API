namespace InventoryAPI.Domain.Entities
{
    /// <summary>
    /// Maps to table <c>SalesWiseGRNDetails</c>. Records which purchase (GRN) each sold
    /// quantity was drawn from, so returns can be credited back to the right batch.
    /// </summary>
    public class SalesWiseGRNDetail
    {
        public int SalesWiseGRNDetailId { get; set; }

        public int SalesInvoiceID { get; set; }

        public int ProductID { get; set; }

        public int PurchaseID { get; set; }

        public decimal SalesQty { get; set; }
    }
}
