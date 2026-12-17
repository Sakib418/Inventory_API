using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventoryAPI.Application.DTOs.Purchase
{
    public class PurchaseDto
    {
        public int PurchaseID { get; set; }
        public string InvoiceNo { get; set; }
        public DateTime PurchaseDate { get; set; }

    }
    public class SupplierPurchaseInvoiceDto
    {
        public int PurchaseDetailID { get; set; }
        public int SupplierID { get; set; }
        public string InvoiceNo { get; set; }
        public int PurchaseID { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal { get; set; }
        public string ProductDescription { get; set; }
    }
    public class InvoiceWisePurchaseDetailDTO
    {
        public int PurchaseDetailID { get; set; }
        public int ProductID { get; set; }
        //public int SalesDetailID { get; set; }
        public DateTime PurchaseDate { get; set; }
        public string? ProductDescription { get; set; }
        public string? Size { get; set; }
        public string ProductCode { get; set; }
        public string? Model { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal { get; set; }
        public string? InvoiceNo { get; set; }
        public decimal GrandTotal { get; set; }
    }

}
