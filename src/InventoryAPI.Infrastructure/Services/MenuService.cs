using InventoryAPI.Application.DTOs.Menu;
using InventoryAPI.Application.Interfaces;
using InventoryAPI.Domain.Entities;
using InventoryAPI.Infrastructure.Identity;
using InventoryAPI.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventoryAPI.Infrastructure.Services
{
    public class MenuService : IMenuService
    {
        private readonly InventoryDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public MenuService(InventoryDbContext db, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        public async Task<List<MenuDto>> GetMenus()
        {
            // Get menus including children
            var allMenus = await _db.Menus
                              .ToListAsync();

            // Build hierarchy
            var menuHierarchy = allMenus
                .Where(m => m.ParentMenuId == null)
                .Select(m => ToMenuDto(m, allMenus))
                .ToList();

            return menuHierarchy;
        }


        public async Task<List<MenuDto>> GetMenusForUserAsync(string userId)
        {
            // Get roles for the user
            var user = await _userManager.FindByIdAsync(userId);
            var roles = await _userManager.GetRolesAsync(user);

            // Resolve role names to their ids (MenuRole references roles by id, not navigation)
            var roleIds = await _db.Roles
                             .Where(r => roles.Contains(r.Name))
                             .Select(r => r.Id)
                             .ToListAsync();

            // Get MenuIds allowed for these roles
            var menuIds = _db.MenuRoles
                             .Where(mr => roleIds.Contains(mr.RoleId))
                             .Select(mr => mr.MenuId)
                             .Distinct();

            // Get menus including children
            var allMenus = _db.Menus
                              .Where(m => menuIds.Contains(m.MenuId) && m.IsActive == true)
                              .ToList();

            // Build hierarchy
            var menuHierarchy = allMenus
                .Where(m => m.ParentMenuId == null)
                .Select(m => ToMenuDto(m, allMenus))
                .ToList();

            return menuHierarchy;
        }

        public async Task<List<MenuDto>> GetRoleWiseMenus(string roleId)
        {
            // Convert roleId from string to Guid
            if (!Guid.TryParse(roleId, out Guid roleGuid))
                throw new ArgumentException("Invalid roleId format", nameof(roleId));

            // Get MenuIds allowed for the role
            var menuIds = _db.MenuRoles
                             .Where(mr => mr.RoleId == roleGuid)
                             .Select(mr => mr.MenuId)
                             .Distinct();
            // Get menus including children
            var allMenus = await _db.Menus
                              .Where(m => menuIds.Contains(m.MenuId))
                              .ToListAsync();
            // Build hierarchy
            var menuHierarchy = allMenus
                .Where(m => m.ParentMenuId == null)
                .Select(m => ToMenuDto(m, allMenus))
                .ToList();
            return menuHierarchy;
        }

        private MenuDto ToMenuDto(Menu menu, List<Menu> allMenus)
        {
            var dto = new MenuDto
            {
                MenuId = menu.MenuId,
                Title = menu.Title,
                Url = menu.Url,
                Icon = menu.Icon,
                Items = allMenus
                    .Where(c => c.ParentMenuId == menu.MenuId)
                    .Select(c => ToMenuDto(c, allMenus))
                    .ToList()
            };
            return dto;
        }

        public async Task<bool> AssignMenuToRole(string roleId, int[] menus)
        {
            if (!Guid.TryParse(roleId, out Guid roleGuid))
                throw new ArgumentException("Invalid roleId format", nameof(roleId));
            List<MenuRole> lst = new List<MenuRole>();
            foreach (int menu in menus)
            {
                MenuRole menuRole = new MenuRole();
                menuRole.RoleId = roleGuid;
                menuRole.MenuId = menu;
                lst.Add(menuRole);
            }
            // Remove existing assignments for the role
            var existingAssignments = _db.MenuRoles.Where(mr => mr.RoleId == roleGuid);
            _db.MenuRoles.RemoveRange(existingAssignments);
            // Add new assignments
            await _db.MenuRoles.AddRangeAsync(lst);
            var result = await _db.SaveChangesAsync();
            return result > 0;
        }

        public async Task<DashboardDto> GetDashboardData()
        {
            var rows = await _db.Set<DashboardDto>()
                                .FromSqlRaw("EXECUTE dbo.sp_Dashboard")
                                .ToListAsync();
            return rows.FirstOrDefault() ?? new DashboardDto();
        }
    }
}
