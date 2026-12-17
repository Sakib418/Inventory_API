using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventoryAPI.Application.DTOs.Menu
{
    public class AssignMenusRequest
    {
        public string RoleId { get; set; }
        public int[] MenuIds { get; set; }
    }
}
