using System.Net;
using InventoryAPI.IntegrationTests.Infrastructure;

namespace InventoryAPI.IntegrationTests;

/// <summary>
/// Invoice, return and voucher numbers come from usp_NextDocumentNumber. They must stay unique
/// under concurrency, stay gapless (a rolled-back posting gives its number back), and continue
/// from numbers issued before the counter table existed.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class NumberingTests(ApiFactory factory) : IAsyncLifetime
{
    private ApiClient _api = null!;
    private Scenario _s = null!;
    private Db Db => factory.Db;

    public async Task InitializeAsync()
    {
        _api = await ApiClient.LoginAsSuperAdminAsync(factory.CreateClient());
        _s = await Scenario.CreateAsync(_api, Db);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Concurrent_sales_all_succeed_with_unique_consecutive_invoice_numbers()
    {
        var a = await _s.ProductAsync("A");
        var batch = await _s.PurchaseAsync((a, 100, 100));

        var attempts = await Task.WhenAll(Enumerable.Range(0, 15).Select(_ =>
            _s.TrySellAsync([(a, 1, 150)], [(a, batch, 1)], paid: 150)));

        Assert.All(attempts, r => Assert.True(r.IsSuccess, r.ToString()));
        var saleIds = attempts.Select(r => r.Body.GetProperty("saleID").GetInt32()).ToArray();

        var serials = new List<int>();
        foreach (var id in saleIds)
            serials.Add(Serial(await Db.ScalarAsync<string>("SELECT InvoiceNo FROM Sales WHERE SaleID = @id", new { id })));

        Assert.Equal(serials.Count, serials.Distinct().Count());
        Assert.Equal(serials.Count, serials.Max() - serials.Min() + 1); // no gaps

        // Each sale posted its own vouchers: no voucher number spans two invoices.
        var shared = await Db.ScalarAsync<int>("""
            SELECT COUNT(*) FROM (
                SELECT VoucherNo FROM AccountTransactions
                GROUP BY VoucherNo HAVING COUNT(DISTINCT Description) > 1) v
            """);
        Assert.Equal(0, shared);
    }

    [Fact]
    public async Task Concurrent_purchases_all_succeed_with_unique_numbers()
    {
        var a = await _s.ProductAsync("A");

        var attempts = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => _s.TryPurchaseAsync((a, 1, 100))));

        Assert.All(attempts, r => Assert.True(r.IsSuccess, r.ToString()));
        var numbers = new List<string>();
        foreach (var r in attempts)
            numbers.Add(await Db.ScalarAsync<string>("SELECT InvoiceNo FROM Purchases WHERE PurchaseID = @id", new { id = r.Body.GetInt32() }));
        Assert.Equal(numbers.Count, numbers.Distinct().Count());
    }

    [Fact]
    public async Task A_rejected_sale_gives_its_invoice_number_back()
    {
        var a = await _s.ProductAsync("A");
        var batch = await _s.PurchaseAsync((a, 5, 100));
        var first = await _s.SellAsync([(a, 1, 150)], [(a, batch, 1)]);

        var rejected = await _s.TrySellAsync([(a, 1000, 150)], [(a, batch, 1000)]);
        Assert.Equal(HttpStatusCode.BadRequest, rejected.Status);

        var second = await _s.SellAsync([(a, 1, 150)], [(a, batch, 1)]);
        Assert.Equal(await InvoiceSerialAsync(first) + 1, await InvoiceSerialAsync(second));
    }

    /// <summary>
    /// Production already holds invoices numbered by the old code, with no counter row. The first
    /// number issued afterwards must continue from the highest existing one.
    /// </summary>
    [Fact]
    public async Task Numbering_continues_from_invoices_issued_before_the_counter_existed()
    {
        var a = await _s.ProductAsync("A");
        var batch = await _s.PurchaseAsync((a, 5, 100));
        var before = await _s.SellAsync([(a, 1, 150)], [(a, batch, 1)]);
        var period = await Db.ScalarAsync<string>("SELECT FORMAT(dbo.fn_BusinessNow(), 'yy-MM')");
        var highest = await Db.ScalarAsync<int>(
            "SELECT MAX(CAST(RIGHT(InvoiceNo, 6) AS INT)) FROM Sales WHERE InvoiceNo LIKE 'S' + @period + '-%'", new { period });

        await Db.ScalarAsync<int>("DELETE FROM DocumentNumberCounters WHERE Series = 'S' AND Period = @period; SELECT 0", new { period });

        var after = await _s.SellAsync([(a, 1, 150)], [(a, batch, 1)]);
        Assert.Equal(highest + 1, await InvoiceSerialAsync(after));
        Assert.True(await InvoiceSerialAsync(after) > await InvoiceSerialAsync(before));
    }

    private async Task<int> InvoiceSerialAsync(int saleId)
        => Serial(await Db.ScalarAsync<string>("SELECT InvoiceNo FROM Sales WHERE SaleID = @saleId", new { saleId }));

    /// <summary>S26-12-000042 → 42.</summary>
    private static int Serial(string documentNo) => int.Parse(documentNo[(documentNo.LastIndexOf('-') + 1)..]);
}
