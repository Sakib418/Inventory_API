using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace InventoryAPI.Infrastructure.Persistence
{
    /// <summary>
    /// Lets <c>dotnet ef</c> build the context without booting the API host. EF sets the current
    /// directory to the startup project, so the API's appsettings files are picked up from there;
    /// <c>ConnectionStrings__DefaultConnection</c> in the environment overrides them.
    /// </summary>
    public class InventoryDbContextFactory : IDesignTimeDbContextFactory<InventoryDbContext>
    {
        public InventoryDbContext CreateDbContext(string[] args)
        {
            var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";

            var configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: true)
                .AddJsonFile($"appsettings.{environment}.json", optional: true)
                .AddEnvironmentVariables()
                .Build();

            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "No 'DefaultConnection' connection string. Set it in the API project's " +
                    $"appsettings.{environment}.json, or in the ConnectionStrings__DefaultConnection " +
                    "environment variable.");

            var options = new DbContextOptionsBuilder<InventoryDbContext>()
                .UseSqlServer(connectionString)
                .Options;

            return new InventoryDbContext(options);
        }
    }
}
