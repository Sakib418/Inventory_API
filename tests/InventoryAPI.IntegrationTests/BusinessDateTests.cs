using InventoryAPI.IntegrationTests.Infrastructure;

namespace InventoryAPI.IntegrationTests;

/// <summary>
/// Dates are the shop's local time (Bangladesh, UTC+06:00), not the server's clock. The database
/// container and Azure run in UTC, so before 06:00 in Dhaka a sale used to be dated, numbered and
/// reported as the previous day. Expected values are computed from UTC here, so these hold
/// whatever time zone the test machine is in.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class BusinessDateTests(ApiFactory factory) : IAsyncLifetime
{
    private static readonly TimeSpan Tolerance = TimeSpan.FromMinutes(2);

    private ApiClient _api = null!;
    private Scenario _s = null!;
    private Db Db => factory.Db;

    public async Task InitializeAsync()
    {
        _api = await ApiClient.LoginAsSuperAdminAsync(factory.CreateClient());
        _s = await Scenario.CreateAsync(_api, Db);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static DateTime BusinessNow => DateTime.UtcNow.AddHours(6);

    private static void AssertBusinessNow(DateTime actual) =>
        Assert.True((actual - BusinessNow).Duration() < Tolerance,
            $"{actual:yyyy-MM-dd HH:mm} is not the shop's time (expected about {BusinessNow:yyyy-MM-dd HH:mm}, UTC+6)");

    [Fact]
    public async Task The_database_business_clock_is_utc_plus_six()
        => AssertBusinessNow(await Db.ScalarAsync<DateTime>("SELECT dbo.fn_BusinessNow()"));

    /// <summary>The POS sends no date: the server's default decides what day the sale is on.</summary>
    [Fact]
    public async Task A_sale_without_a_date_is_dated_in_the_shops_time()
    {
        var a = await _s.ProductAsync("A");
        var batch = await _s.PurchaseAsync((a, 3, 10));
        var sale = await _s.SellAsync([(a, 1, 25)], [(a, batch, 1)]);

        AssertBusinessNow(await Db.ScalarAsync<DateTime>("SELECT SaleDate FROM Sales WHERE SaleID = @sale", new { sale }));
        var invoiceNo = await Db.ScalarAsync<string>("SELECT InvoiceNo FROM Sales WHERE SaleID = @sale", new { sale });
        Assert.StartsWith($"S{BusinessNow:yy-MM}-", invoiceNo);
    }

    /// <summary>The purchase return date and its ledger rows are set by the procedure itself.</summary>
    [Fact]
    public async Task A_purchase_return_and_its_ledger_rows_are_dated_in_the_shops_time()
    {
        var a = await _s.ProductAsync("A");
        var purchase = await _s.PurchaseAsync((a, 5, 100));
        var line = await _s.PurchaseLineAsync(purchase, a);
        var res = await _s.TryPurchaseReturnAsync(purchase, a, line, 1);
        Assert.True(res.IsSuccess, res.ToString());

        AssertBusinessNow(await Db.ScalarAsync<DateTime>(
            "SELECT MAX(ReturnDate) FROM PurchaseReturns WHERE PurchaseID = @purchase", new { purchase }));
        AssertBusinessNow(await Db.ScalarAsync<DateTime>(
            "SELECT MAX(CreatedDate) FROM AccountTransactions WHERE RefType = 'Supplier' AND RefID = @id", new { id = _s.SupplierId }));
    }

    /// <summary>
    /// A column default that referenced fn_BusinessNow would make SQL Server refuse any later
    /// CREATE OR ALTER of the function (so a migration editing it would fail). The defaults use
    /// an inline expression instead; re-running the deployed file must keep working.
    /// </summary>
    [Fact]
    public async Task The_business_clock_function_can_still_be_altered_after_migrating()
    {
        var assembly = typeof(InventoryAPI.Infrastructure.Persistence.InventoryDbContext).Assembly;
        var resource = assembly.GetManifestResourceNames().Single(n => n.EndsWith("fn_BusinessNow.sql"));
        using var reader = new StreamReader(assembly.GetManifestResourceStream(resource)!);

        await Db.ScalarAsync<object>(await reader.ReadToEndAsync()); // throws if SQL Server refuses

        AssertBusinessNow(await Db.ScalarAsync<DateTime>("SELECT dbo.fn_BusinessNow()"));
        Assert.Equal(0, await Db.ScalarAsync<int>(
            "SELECT COUNT(*) FROM sys.default_constraints WHERE definition LIKE '%fn_BusinessNow%'"));
    }

    [Fact]
    public async Task A_new_brand_is_stamped_with_the_shops_time()
        => AssertBusinessNow(await Db.ScalarAsync<DateTime>(
            "SELECT TOP 1 CreatedAt FROM Brands WHERE BrandName LIKE 'Brand-%' ORDER BY BrandID DESC")); // made by Scenario

    [Fact]
    public async Task A_new_customer_is_stamped_with_the_shops_time()
        => AssertBusinessNow(await Db.ScalarAsync<DateTime>(
            "SELECT CreateAt FROM Customers WHERE CustomerID = @id", new { id = _s.CustomerId }));
}
