namespace InventoryAPI.Domain.Entities
{
    /// <summary>Maps to table <c>QuotationDetails</c>.</summary>
    public class QuotationDetail
    {
        public int QuotationDetailsID { get; set; }

        public int QuotationHeaderID { get; set; }

        public int ProductID { get; set; }

        public decimal Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        public decimal NetAmount { get; set; }

        public QuotationHeader? QuotationHeader { get; set; }
    }
}
