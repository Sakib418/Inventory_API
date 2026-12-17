using System.Net;
using InventoryAPI.IntegrationTests.Infrastructure;

namespace InventoryAPI.IntegrationTests;

/// <summary>
/// Postings that break a stock rule. Each must be refused with a 400 whose message says why, and
/// must write nothing at all: no header, no lines, no ledger rows, no stock or batch movement.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class StockGuardTests(ApiFactory factory) : IAsyncLifetime
{
    private ApiClient _api = null!;
    private Scenario _s = null!;
    private int _a, _b, _p1, _p2;
    private Db Db => factory.Db;

    /// <summary>A: batches P1 (10) and P2 (5); B: 5 in P1. Then 12 of A sold (P1 emptied, 3 left in P2).</summary>
    public async Task InitializeAsync()
    {
        _api = await ApiClient.LoginAsSuperAdminAsync(factory.CreateClient());
        _s = await Scenario.CreateAsync(_api, Db);
        _a = await _s.ProductAsync("A");
        _b = await _s.ProductAsync("B");
        _p1 = await _s.PurchaseAsync((_a, 10, 100), (_b, 5, 200));
        _p2 = await _s.PurchaseAsync((_a, 5, 120));
        await _s.SellAsync([(_a, 12, 150)], [(_a, _p1, 10), (_a, _p2, 2)]);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public Task Selling_more_than_is_on_hand()
        => AssertRejected(() => _s.TrySellAsync([(_a, 1000, 150)], [(_a, _p2, 1000)]), "Insufficient stock");

    [Fact]
    public Task Taking_more_from_a_batch_than_it_has_left()
        => AssertRejected(() => _s.TrySellAsync([(_a, 2, 150)], [(_a, _p1, 2)]), "has only 0");

    [Fact]
    public Task Allocations_that_do_not_add_up_to_the_quantity_sold()
        => AssertRejected(() => _s.TrySellAsync([(_a, 3, 150)], [(_a, _p2, 1)]), "must match");

    [Fact]
    public Task A_sale_with_no_batch_allocation()
        => AssertRejected(() => _s.TrySellAsync([(_a, 1, 150)], []), "must match");

    [Fact]
    public Task A_zero_quantity_line()
        => AssertRejected(() => _s.TrySellAsync([(_a, 0, 150)], []), "greater than zero");

    /// <summary>Used to leave an invoice and two ledger rows behind with no lines.</summary>
    [Fact]
    public Task A_paid_sale_with_no_payment_ledger()
        => AssertRejected(() => _s.TrySellAsync([(_a, 1, 150)], [(_a, _p2, 1)], paid: 150, ledger: 0), "ledger");

    /// <summary>The first line is valid; it must be rolled back with the rest.</summary>
    [Fact]
    public Task A_sale_whose_second_line_oversells()
        => AssertRejected(() => _s.TrySellAsync([(_a, 1, 150), (_b, 50, 300)], [(_a, _p2, 1), (_b, _p1, 50)]), "Insufficient stock");

    /// <summary>The first line is valid; it must be rolled back with the rest.</summary>
    [Fact]
    public Task A_purchase_with_an_unknown_product_on_a_later_line()
        => AssertRejected(() => _s.TryPurchaseAsync((_a, 5, 100), (999_999, 1, 10)), "does not exist");

    [Fact]
    public async Task Returning_more_than_the_invoice_line_sold()
    {
        var sale = await LatestSaleOfAAsync();
        await AssertRejected(async () => await _s.TrySalesReturnAsync(sale, _a, await _s.SaleLineAsync(sale, _a), _p1, 50), "the invoice sold 12");
    }

    [Fact]
    public async Task Returning_more_to_a_batch_than_it_supplied_to_the_sale()
    {
        var sale = await LatestSaleOfAAsync();
        await AssertRejected(async () => await _s.TrySalesReturnAsync(sale, _a, await _s.SaleLineAsync(sale, _a), _p2, 3), "this sale took 2 from it");
    }

    /// <summary>All 10 units of P1/A were sold; they cannot also go back to the supplier.</summary>
    [Fact]
    public async Task Returning_already_sold_stock_to_the_supplier()
    {
        var line = await _s.PurchaseLineAsync(_p1, _a);
        await AssertRejected(() => _s.TryPurchaseReturnAsync(_p1, _a, line, 10), "only 0 of that batch");
    }

    private Task<int> LatestSaleOfAAsync()
        => Db.ScalarAsync<int>("SELECT MAX(SaleID) FROM SaleDetails WHERE ProductID = @a", new { a = _a });

    private async Task AssertRejected(Func<Task<ApiResponse>> post, string messageContains)
    {
        var before = await Db.SnapshotAsync();

        var res = await post();

        Assert.Equal(HttpStatusCode.BadRequest, res.Status);
        Assert.Contains(messageContains, res.Error, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(before, await Db.SnapshotAsync());
        await _s.AssertStockMatchesBatchesAsync(_a);
        await _s.AssertStockMatchesBatchesAsync(_b);
    }
}
