using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;

namespace InventoryAPI.IntegrationTests.Infrastructure;

/// <summary>
/// Runs the real API in-process against a throwaway SQL Server container. The database is built
/// purely by the app's own startup path (migrations + Identity seeding), so every run also proves
/// that an empty database migrates into a working system.
/// </summary>
/// <remarks>Requires Docker. GitHub's ubuntu runners have it.</remarks>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string JwtSecret = "integration-tests-only-secret-0123456789-abcdefghijklmnopqrstuvwxyz";

    private readonly MsSqlContainer _sql = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    public string ConnectionString { get; private set; } = string.Empty;

    public Db Db { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _sql.StartAsync();

        ConnectionString = new SqlConnectionStringBuilder(_sql.GetConnectionString())
        {
            InitialCatalog = "InventoryIntegrationTests",
            TrustServerCertificate = true,
            MultipleActiveResultSets = true,
        }.ConnectionString;
        Db = new Db(ConnectionString);

        // Environment variables outrank any developer appsettings.Development.json, and are read
        // eagerly by WebApplication.CreateBuilder (Program reads JWT settings at startup).
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", ConnectionString);
        Environment.SetEnvironmentVariable("Database__AutoMigrateOnStartup", "true");
        Environment.SetEnvironmentVariable("JWT__Secret", JwtSecret);
        Environment.SetEnvironmentVariable("JWT__ValidIssuer", "InventoryAPI");
        Environment.SetEnvironmentVariable("JWT__ValidAudience", "InventoryAPIClient");

        // Start the host now: runs migrations and seeds the superadmin before any test.
        _ = Server;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
        => builder.UseEnvironment("Development"); // startup failures rethrow instead of being swallowed

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _sql.DisposeAsync();
    }
}

/// <summary>One container and one API host for the whole suite; tests in it run sequentially.</summary>
[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "api";
}
