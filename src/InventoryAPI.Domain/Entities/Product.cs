using System;
using System.Collections.Generic;

namespace InventoryAPI.Domain.Entities
{
    /// <summary>Maps to table <c>Products</c>.</summary>
    public class Product
    {
        public int ProductID { get; set; }

        public string ProductCode { get; set; } = string.Empty;

        public string ProductDescription { get; set; } = string.Empty;

        public int CategoryID { get; set; }

        public int BrandID { get; set; }

        public string? MeasureUnit { get; set; }

        public decimal SalePrice { get; set; }

        public int ReorderLevel { get; set; }

        public string? Barcode { get; set; }

        public bool IsActive { get; set; } = true;

        public string? Size { get; set; }

        public string? Code { get; set; }

        public string? Model { get; set; }

        public DateTime? EnteredOn { get; set; }

        /// <summary>Stock in hand. Maintained by the purchase/sales stored procedures.</summary>
        /// <summary>Stock on hand. Never NULL; kept equal to the sum of the product's batch availability.</summary>
        public decimal SIH { get; set; }

        public Category? Category { get; set; }

        public Brand? Brand { get; set; }
    }
}
