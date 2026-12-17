using InventoryAPI.Domain.Common;
using System;

namespace InventoryAPI.Domain.Entities
{
    /// <summary>Maps to table <c>Categories</c>.</summary>
    public class Category
    {
        public int CategoryID { get; set; }

        public string CategoryName { get; set; } = string.Empty;

        public Guid? CreatedBy { get; set; }

        public DateTime? CreatedAt { get; set; } = BusinessClock.Now;

        public Guid? UpdatedBy { get; set; }

        public DateTime? UpdatedAt { get; set; }
    }
}
