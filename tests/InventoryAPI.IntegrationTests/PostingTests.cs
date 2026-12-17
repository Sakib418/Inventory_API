using System.Net;
using InventoryAPI.IntegrationTests.Infrastructure;

namespace InventoryAPI.IntegrationTests;

/// <summary>The normal flows: purchase, sale across batches, and both kinds of return.</summary>
[Collection(ApiCollection.Name)]
public sealed class PostingTests(ApiFactory factory) : IAsyncLifetime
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
    public async Task Purchase_raises_stock_and_opens_a_batch_per_purchase()
    {
        var a = await _s.ProductAsync("A");
        var p1 = await _s.PurchaseAsync((a, 10, 100));
        var p2 = await _s.PurchaseAsync((a, 5, 120));

        Assert.Equal(15, await Db.StockAsync(a));
        Assert.Equal(10, await Db.BatchAsync(a, p1));
        Assert.Equal(5, await Db.BatchAsync(a, p2));
        await _s.AssertStockMatchesBatchesAsync(a);
    }

    [Fact]
    public async Task Sale_draws_from_the_allocated_batches_and_the_picker_reflects_it()
    {
        var a = await _s.ProductAsync("A");
        var p1 = await _s.PurchaseAsync((a, 10, 100));
        var p2 = await _s.PurchaseAsync((a, 5, 120));

        await _s.SellAsync([(a, 12, 150)], [(a, p1, 10), (a, p2, 2)]);

        Assert.Equal(3, await Db.StockAsync(a));
        Assert.Equal(0, await Db.BatchAsync(a, p1));
        Assert.Equal(3, await Db.BatchAsync(a, p2));
        await _s.AssertStockMatchesBatchesAsync(a);

        // The sales screen's batch picker hides the exhausted batch and shows what is left.
        var picker = await _api.GetAsync($"/api/Sales/sales/Purchase/{a}");
        Assert.Equal(HttpStatusCode.OK, picker.Status);
        var batches = picker.Body.EnumerateArray().Select(b => (b.GetProperty("purchaseId").GetInt32(), b.GetProperty("sih").GetDecimal())).ToList();
        Assert.Equal([(p2, 3m)], batches);
    }

    /// <summary>
    /// The POS sends the logged-in user's Identity GUID as "userID". Sale.UserID is an int, so
    /// binding used to reject every sale from the UI with a 400 before it reached the server code.
    /// </summary>
    [Fact]
    public async Task A_sale_posted_like_the_POS_with_a_GUID_userID_succeeds_and_records_the_token_user()
    {
        var a = await _s.ProductAsync("A");
        var batch = await _s.PurchaseAsync((a, 5, 100));

        var res = await _api.PostAsync("/api/Sales/sales", new
        {
            customerID = _s.CustomerId,
            subtotal = 150,
            discount = 0,
            vat = 0,
            paidAmount = 150,
            dueAmount = 0,
            userID = _s.UserId, // what the frontend actually sends
            paymentLedgerID = Scenario.CashLedger,
            saleDetails = new[] { new { productID = a, quantity = 1, unitPrice = 150, itemDiscount = 0 } },
            salesWiseGRNDetails = new[] { new { productID = a, purchaseID = batch, salesQty = 1 } },
        });

        Assert.True(res.IsSuccess, res.ToString());
        var saleId = res.Body.GetProperty("saleID").GetInt32();
        var users = await Db.RowsAsync("""
            SELECT DISTINCT UserID FROM AccountTransactions
            WHERE Description LIKE '%' + (SELECT InvoiceNo FROM Sales WHERE SaleID = @saleId)
            """, new { saleId });
        Assert.Single(users);
        Assert.Equal(_s.UserId, (string)users[0]["UserID"]!, ignoreCase: true);
    }

    [Fact]
    public async Task Return_lookup_lists_only_the_batches_that_invoice_drew_from()
    {
        var a = await _s.ProductAsync("A");
        var p1 = await _s.PurchaseAsync((a, 10, 100));
        var p2 = await _s.PurchaseAsync((a, 10, 100));
        var p3 = await _s.PurchaseAsync((a, 10, 100));
        await _s.SellAsync([(a, 3, 150)], [(a, p3, 3)]); // a different invoice, from another batch
        var sale = await _s.SellAsync([(a, 4, 150)], [(a, p1, 2), (a, p2, 2)]);

        var lines = await _api.GetAsync($"/api/Sales/sales/invoiceDetails/{sale}");

        Assert.Equal(HttpStatusCode.OK, lines.Status);
        var batches = lines.Body.EnumerateArray().Select(l => l.GetProperty("grnId").GetInt32()).Order().ToList();
        Assert.Equal([p1, p2], batches);
    }

    [Fact]
    public async Task Sales_return_puts_stock_back_into_the_batch_it_came_from()
    {
        var a = await _s.ProductAsync("A");
        var p1 = await _s.PurchaseAsync((a, 10, 100));
        var sale = await _s.SellAsync([(a, 6, 150)], [(a, p1, 6)]);

        var res = await _s.TrySalesReturnAsync(sale, a, await _s.SaleLineAsync(sale, a), p1, 2);

        Assert.True(res.IsSuccess, res.ToString());
        Assert.Equal(6, await Db.StockAsync(a));
        Assert.Equal(6, await Db.BatchAsync(a, p1));
        await _s.AssertStockMatchesBatchesAsync(a);
    }

    [Fact]
    public async Task Purchase_return_reduces_the_batch_and_posts_to_the_purchase_return_ledger()
    {
        var b = await _s.ProductAsync("B");
        var p1 = await _s.PurchaseAsync((b, 5, 200));

        var res = await _s.TryPurchaseReturnAsync(p1, b, await _s.PurchaseLineAsync(p1, b), 2, 200);

        Assert.True(res.IsSuccess, res.ToString()); // was HTTP 500: posted to GL 18, which does not exist
        Assert.Equal(3, await Db.StockAsync(b));
        Assert.Equal(3, await Db.BatchAsync(b, p1));
        await _s.AssertStockMatchesBatchesAsync(b);

        var ledger = await Db.ScalarAsync<int>("""
            SELECT TOP 1 PaymentLedger FROM AccountTransactions
            WHERE TransType = 'Return' AND RefType = 'GL' AND Description LIKE 'Purchase Return%'
            ORDER BY TransactionID DESC
            """);
        Assert.Equal(17, ledger); // "Purchase Return" in the seeded chart of accounts
    }
}
