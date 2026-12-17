using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventoryAPI.Application.DTOs.Sales
{
    public class SalesDTO
    {
        // Header fields
        public int SaleID { get; set; }
        public string InvoiceNo { get; set; }
        public int? CustomerID { get; set; }
        public DateTime SaleDate { get; set; }
        public decimal Subtotal { get; set; }
        public decimal Discount { get; set; }
        public decimal VAT { get; set; }
        public decimal GrandTotal { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal DueAmount { get; set; }
        /// <summary>NULL for sales posted since the user comes from the JWT (Sales.UserID is no longer written).</summary>
        public int? UserID { get; set; }

        // Detail fields
        public int SaleDetailID { get; set; }
        public int ProductID { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal { get; set; }
    }
}
