using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventoryAPI.Application.DTOs.Menu
{
    public class MenuDto
    {
        public int MenuId { get; set; }
        public string Title { get; set; } = null!;
        public string? Url { get; set; }
        public string? Icon { get; set; }
        public List<MenuDto> Items { get; set; } = new();
    }
}
