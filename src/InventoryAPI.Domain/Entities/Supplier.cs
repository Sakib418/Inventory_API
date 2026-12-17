using System;

namespace InventoryAPI.Domain.Entities
{
    /// <summary>Maps to table <c>Suppliers</c>.</summary>
    public class Supplier
    {
        public int SupplierID { get; set; }

        public string SupplierName { get; set; } = string.Empty;

        public string? Phone { get; set; }

        public string? Email { get; set; }

        public string? Address { get; set; }

        public decimal OpeningBalance { get; set; }

        public decimal OutstandingBalance { get; set; }

        public Guid? CreatedBy { get; set; }

        public DateTime? CreateAt { get; set; }
    }
}
