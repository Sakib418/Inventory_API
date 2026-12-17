using InventoryAPI.Domain.Entities;
using InventoryAPI.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventoryAPI.Infrastructure.Persistence
{
    public static class SeedData
    {
        public static async Task SeedRoles(RoleManager<IdentityRole<Guid>> roleManager)
        {
            string[] roleNames = { "Admin","SuperAdmin", "User" };

            foreach (var role in roleNames)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole<Guid>(role));
                }
            }
        }

        public static async Task SeedSuperAdmin(
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole<Guid>> roleManager,
    InventoryDbContext dbContext)
        {
            // Ensure SuperAdmin role exists
            var superAdminRole = "SuperAdmin";
            if (!await roleManager.RoleExistsAsync(superAdminRole))
            {
                await roleManager.CreateAsync(new IdentityRole<Guid>(superAdminRole));
            }

            // Create SuperAdmin user if not exists
            var superAdminEmail = "superadmin@inventory.com";
            var superAdminUser = await userManager.FindByEmailAsync(superAdminEmail);

            if (superAdminUser == null)
            {
                superAdminUser = new ApplicationUser
                {
                    UserName = superAdminEmail,
                    Email = superAdminEmail,
                    EmailConfirmed = true,
                    FullName = "Super Administrator"
                };

                var result = await userManager.CreateAsync(superAdminUser, "SuperAdmin@123"); // strong default password
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(superAdminUser, superAdminRole);
                }
            }

            var superAdmin = await roleManager.FindByNameAsync(superAdminRole);
            // Assign all menus to SuperAdmin
            var allMenus = dbContext.Menus.ToList();
            foreach (var menu in allMenus)
            {
                if (!dbContext.MenuRoles.Any(um => um.RoleId == superAdmin.Id && um.MenuId == menu.MenuId))
                {
                    dbContext.MenuRoles.Add(new MenuRole
                    {
                        RoleId = superAdmin.Id,
                        MenuId = menu.MenuId
                    });
                }
            }

            await dbContext.SaveChangesAsync();
        }


    }
}
