using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventoryAPI.Application.DTOs.Menu
{
    public class DashboardDto
    {
        public decimal TodaySales { get; set; }
        public decimal MonthlySales { get; set; }
        public decimal TodayPurchases { get; set; }
        public decimal MonthlyPurchases { get; set; }
        public decimal TotalSupplierDue { get; set; }
        public decimal TotalCustomerDue { get; set; }
        public decimal TodayPurchasesReturn { get; set; }
        public decimal TodaySalesReturn { get; set; }
    }

}
