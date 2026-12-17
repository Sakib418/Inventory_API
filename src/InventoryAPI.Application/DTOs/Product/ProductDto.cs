using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventoryAPI.Application.DTOs.Product
{
    public class ProductDto
    {
        public int ProductId { get; set; }
        public string? ProductDescription { get; set; }
        public ProductDto() { } 
    }
}
