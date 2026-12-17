using InventoryAPI.Application.DTOs.Menu;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventoryAPI.Application.Interfaces
{
    public interface IMenuService
    {
        Task<List<MenuDto>> GetMenus();
        Task<List<MenuDto>> GetMenusForUserAsync(string userId);
        Task<List<MenuDto>> GetRoleWiseMenus(string roleId);
        Task<bool> AssignMenuToRole(string roleId, int[] menus);
        Task<DashboardDto> GetDashboardData();
    }
}
