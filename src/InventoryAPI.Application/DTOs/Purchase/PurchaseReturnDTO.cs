using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventoryAPI.Application.DTOs.Purchase
{
    public class PurchaseReturnDTO
    {
        public int PRDetailID { get; set; }
        public int PurchaseReturnID { get; set; }
        public int PurchaseID { get; set; }
        public string PurchaseNo { get; set; }
        public string PurchaseReturnNo { get; set; }
        public DateTime ReturnDate { get; set; }
        public string Reason { get; set; }
        public int UserID { get; set; }

        
        public string ProductDescription { get; set; }
        public int ProductID { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Subtotal { get; set; }
    }
}
