using System;

namespace InventoryAPI.Domain.Entities
{
    /// <summary>Maps to table <c>Customers</c>.</summary>
    public class Customer
    {
        public int CustomerID { get; set; }

        public string CustomerName { get; set; } = string.Empty;

        public string? Phone { get; set; }

        public string? Email { get; set; }

        public string? Address { get; set; }

        /// <summary>In days.</summary>
        public int? CreditPeriod { get; set; }

        public decimal OpeningBalance { get; set; }

        public decimal? OutstandingBalance { get; set; }

        /// <summary>Maps to the lower-cased <c>creditLimit</c> column.</summary>
        public decimal? CreditLimit { get; set; }

        public Guid? CreatedBy { get; set; }

        public DateTime? CreateAt { get; set; }
    }
}
