using InventoryAPI.IntegrationTests.Infrastructure;

namespace InventoryAPI.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class ConcurrencyTests(ApiFactory factory)
{
    /// <summary>
    /// Ten tills sell the last five units at the same moment: exactly five sales go through, the
    /// other five are refused with a 400 (out of stock), and nothing is oversold or left half-written.
    /// Before the numbering fix, several attempts also died with a 500 on a duplicate invoice number.
    /// </summary>
    [Fact]
    public async Task Concurrent_sales_of_the_last_units_sell_exactly_the_stock()
    {
        var api = await ApiClient.LoginAsSuperAdminAsync(factory.CreateClient());
        var s = await Scenario.CreateAsync(api, factory.Db);
        var a = await s.ProductAsync("A");
        var batch = await s.PurchaseAsync((a, 5, 100));

        var attempts = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ =>
            s.TrySellAsync([(a, 1, 150)], [(a, batch, 1)])));

        Assert.Equal(5, attempts.Count(r => r.IsSuccess));
        Assert.All(attempts.Where(r => !r.IsSuccess), r => Assert.Equal(System.Net.HttpStatusCode.BadRequest, r.Status));
        Assert.Equal(0, await factory.Db.StockAsync(a));
        Assert.Equal(0, await factory.Db.BatchAsync(a, batch));
        await s.AssertStockMatchesBatchesAsync(a);

        var headersWithoutLines = await factory.Db.ScalarAsync<int>(
            "SELECT COUNT(*) FROM Sales s WHERE NOT EXISTS (SELECT 1 FROM SaleDetails d WHERE d.SaleID = s.SaleID)");
        Assert.Equal(0, headersWithoutLines);
    }
}
