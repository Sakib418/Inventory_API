namespace InventoryAPI.Domain.Entities
{
    /// <summary>Maps to table <c>Company</c>. Supplies the header shown on every report.</summary>
    public class Company
    {
        public int CompanyID { get; set; }

        public string CompanyName { get; set; } = string.Empty;

        public string? Phone { get; set; }

        public string? Email { get; set; }

        public string? Address { get; set; }
    }
}
