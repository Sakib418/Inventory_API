using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventoryAPI.Application.DTOs.Sales
{
    public class ItemWiseGRN
    {
        public int? ProductId { get; set; }


        public int? PurchaseId { get; set; }
        public string? PurchaseInvoiceNo { get; set; }
        public string? ProductDescription { get; set; }


        public decimal? SIH { get; set; }
    }
}
