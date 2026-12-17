using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventoryAPI.Application.DTOs.Sales
{
    public class SalesReturnDTO
    {
       
        public int SRDetailID { get; set; }
        public string SalesReturnNo { get; set; }
        public DateTime ReturnDate { get; set; }
        public string? Reason { get; set; }
        public string? UserID { get; set; }
        public string? ProductDescription { get; set; }
        public decimal Quantity { get; set; }
        public decimal? UnitPrice { get; set; }
        public decimal? Subtotal { get; set; }
        public int? GRNNo { get; set; }

    }
    public class CustomerWiseSalesInvoiceDTO
    {
        public int SaleID { get; set; }
        public string SalesInvoiceNo { get; set; }
    }
    public class InvoiceWiseSaleDetailDTO
    {
        public int SaleDetailID { get; set; }
        public int ProductID { get; set; }
        public DateTime SaleDate { get; set; }
        public string ProductDescription { get; set; }
        public string? Size { get; set; }
        public string? ProductCode { get; set; }
        public string? Model { get; set; }
        public decimal Quantity { get; set; }
        public string GRNNo { get; set; }
        public decimal? UnitPrice { get; set; }
        public decimal? LineTotal { get; set; }
        public decimal? ItemDiscount { get; set; }
        public decimal GrandTotal { get; set; }
        public decimal? TotalDiscount { get; set; }
        public int GRNId { get; set; }
    }
}


