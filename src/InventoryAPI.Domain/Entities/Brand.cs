using InventoryAPI.Domain.Common;
using System;

namespace InventoryAPI.Domain.Entities
{
    /// <summary>Maps to table <c>Brands</c>.</summary>
    public class Brand
    {
        public int BrandID { get; set; }

        public string BrandName { get; set; } = string.Empty;

        public Guid? CreatedBy { get; set; }

        public DateTime? CreatedAt { get; set; } = BusinessClock.Now;
    }
}
