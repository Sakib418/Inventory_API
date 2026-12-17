using InventoryAPI.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace InventoryAPI.Infrastructure.Persistence
{
    /// <summary>
    /// Brings the database up to date and seeds the data the application needs to be usable.
    /// <para>
    /// Migrations own the entire schema — tables, stored procedures, functions and the static
    /// lookup data. Only the ASP.NET Identity records are seeded here, because creating a user
    /// requires <see cref="UserManager{TUser}"/> to hash the password, which a migration cannot do.
    /// </para>
    /// </summary>
    public static class DbInitializer
    {
        /// <summary>
        /// Applies pending migrations (when enabled) and seeds Identity. Ordering matters:
        /// <see cref="SeedData.SeedSuperAdmin"/> reads <c>Menus</c> and needs the roles to exist.
        /// </summary>
        public static async Task InitializeAsync(
            IServiceProvider services,
            IHostEnvironment environment,
            IConfiguration configuration)
        {
            var db = services.GetRequiredService<InventoryDbContext>();

            // On by default in Development so a fresh clone just runs. Off by default in
            // Production, where two instances racing MigrateAsync() during a scale-out or slot
            // swap can deadlock — deploy there with `dotnet ef migrations script --idempotent`.
            var autoMigrate = configuration.GetValue(
                "Database:AutoMigrateOnStartup", environment.IsDevelopment());

            if (autoMigrate)
                await db.Database.MigrateAsync();

            var roleManager = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

            await SeedData.SeedRoles(roleManager);
            await SeedData.SeedSuperAdmin(userManager, roleManager, db);
        }
    }
}
