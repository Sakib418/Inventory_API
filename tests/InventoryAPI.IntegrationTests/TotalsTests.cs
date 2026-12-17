using System.Net;
using InventoryAPI.IntegrationTests.Infrastructure;

namespace InventoryAPI.IntegrationTests;

/// <summary>
/// Header totals are derived from the lines on the server (DocumentTotals): a request whose header
/// the lines do not support is refused, and what is stored always follows from the lines.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class TotalsTests(ApiFactory factory) : IAsyncLifetime
{
    private ApiClient _api = null!;
    private Scenario _s = null!;
    private int _a, _b, _batch;
    private Db Db => factory.Db;

    public async Task InitializeAsync()
    {
        _api = await ApiClient.LoginAsSuperAdminAsync(factory.CreateClient());
        _s = await Scenario.CreateAsync(_api, Db);
        _a = await _s.ProductAsync("A");
        _b = await _s.ProductAsync("B");
        _batch = await _s.PurchaseAsync((_a, 50, 60), (_b, 50, 40));
    }

    public Task DisposeAsync() => Task.CompletedTask;

    /// <summary>
    /// The exact arithmetic of the POS screen: item discount is a percentage, the header discount
    /// is the invoice discount plus the item-discount amounts, VAT is a percentage of what is left.
    /// </summary>
    [Fact]
    public async Task A_sale_built_like_the_POS_is_stored_with_the_totals_the_customer_saw()
    {
        // 2 x 100 at 10% off, 3 x 50; invoice discount 20; VAT 5%.
        var subtotal = 2 * 100m + 3 * 50m;                  // 350
        var itemDiscounts = 2 * 100m * 0.10m;               // 20
        var invoiceDiscount = 20m;
        var taxable = subtotal - itemDiscounts - invoiceDiscount; // 310
        var vat = taxable * 5 / 100;                        // 15.50
        var grandTotal = taxable + vat;                     // 325.50

        var res = await PostSaleAsync(subtotal, itemDiscounts + invoiceDiscount, vat, paid: grandTotal,
            lines: [(_a, 2, 100, 10), (_b, 3, 50, 0)]);

        Assert.True(res.IsSuccess, res.ToString());
        var sale = (await Db.RowsAsync("SELECT Subtotal, Discount, VAT, GrandTotal, PaidAmount, DueAmount FROM Sales WHERE SaleID = @id",
            new { id = res.Body.GetProperty("saleID").GetInt32() }))[0];
        Assert.Equal(350m, sale["Subtotal"]);
        Assert.Equal(40m, sale["Discount"]);
        Assert.Equal(15.50m, sale["VAT"]);
        Assert.Equal(325.50m, sale["GrandTotal"]);
        Assert.Equal(0m, sale["DueAmount"]);

        var lineTotal = await Db.ScalarAsync<decimal>(
            "SELECT LineTotal FROM SaleDetails WHERE SaleID = @id AND ProductID = @a", new { id = res.Body.GetProperty("saleID").GetInt32(), a = _a });
        Assert.Equal(180m, lineTotal); // 2 x 100 less 10%; it used to ignore the discount
    }

    [Fact]
    public async Task VAT_is_computed_by_the_server_when_the_rate_is_sent()
    {
        var res = await PostSaleAsync(subtotal: 200, discount: 0, vat: 0, paid: 0, lines: [(_a, 2, 100, 0)], vatPercent: 7.5m);

        Assert.True(res.IsSuccess, res.ToString());
        Assert.Equal(15m, await Db.ScalarAsync<decimal>("SELECT VAT FROM Sales WHERE SaleID = @id", new { id = res.Body.GetProperty("saleID").GetInt32() }));
    }

    /// <summary>Change handed back is not a payment: the receipt and the due stop at the grand total.</summary>
    [Fact]
    public async Task Paying_more_than_the_total_records_only_the_total_as_received()
    {
        var res = await PostSaleAsync(subtotal: 95, discount: 0, vat: 0, paid: 100, lines: [(_a, 1, 95, 0)]);

        Assert.True(res.IsSuccess, res.ToString());
        var id = res.Body.GetProperty("saleID").GetInt32();
        var sale = (await Db.RowsAsync("SELECT PaidAmount, DueAmount FROM Sales WHERE SaleID = @id", new { id }))[0];
        Assert.Equal(95m, sale["PaidAmount"]);
        Assert.Equal(0m, sale["DueAmount"]); // was -5: the customer "in credit" for their own change
        var receipt = await Db.ScalarAsync<decimal>(
            "SELECT Amount FROM AccountTransactions WHERE TransType = 'Receive' AND DrCrType = 'Dr' AND Description LIKE '%' + (SELECT InvoiceNo FROM Sales WHERE SaleID = @id)", new { id });
        Assert.Equal(95m, receipt);
    }

    [Fact]
    public Task A_sale_whose_subtotal_the_lines_do_not_support()
        => AssertRejected(() => PostSaleAsync(subtotal: 99_999, discount: 0, vat: 0, paid: 0, lines: [(_a, 1, 10, 0)]), "does not match the lines");

    [Fact]
    public Task A_sale_whose_discount_leaves_out_the_line_discounts()
        => AssertRejected(() => PostSaleAsync(subtotal: 200, discount: 0, vat: 0, paid: 0, lines: [(_a, 2, 100, 50)]), "line discounts");

    [Fact]
    public Task A_sale_discounted_below_zero()
        => AssertRejected(() => PostSaleAsync(subtotal: 100, discount: 150, vat: 0, paid: 0, lines: [(_a, 1, 100, 0)]), "more than the subtotal");

    [Fact]
    public Task A_line_discount_over_100_percent()
        => AssertRejected(() => PostSaleAsync(subtotal: 100, discount: 150, vat: 0, paid: 0, lines: [(_a, 1, 100, 150)]), "between 0 and 100");

    [Fact]
    public Task VAT_larger_than_the_taxable_amount()
        => AssertRejected(() => PostSaleAsync(subtotal: 100, discount: 0, vat: 500, paid: 0, lines: [(_a, 1, 100, 0)]), "VAT");

    [Fact]
    public Task A_purchase_whose_subtotal_the_lines_do_not_support()
        => AssertRejected(() => PostPurchaseAsync(subtotal: 99_999, discount: 0, paid: 0, (_a, 1, 10)), "does not match the lines");

    [Fact]
    public Task A_purchase_paid_more_than_its_total()
        => AssertRejected(() => PostPurchaseAsync(subtotal: 100, discount: 0, paid: 500, (_a, 1, 100)), "more than the purchase total");

    [Fact]
    public Task A_purchase_with_a_negative_discount()
        => AssertRejected(() => PostPurchaseAsync(subtotal: 100, discount: -10, paid: 0, (_a, 1, 100)), "Discount");

    /// <summary>The customer paid 90 a unit (100 less 10%); refunding 100 would pay out more than came in.</summary>
    [Fact]
    public async Task A_refund_above_what_the_customer_paid_is_refused_but_the_paid_price_is_fine()
    {
        var sold = await PostSaleAsync(subtotal: 200, discount: 20, vat: 0, paid: 0, lines: [(_a, 2, 100, 10)]);
        Assert.True(sold.IsSuccess, sold.ToString());
        var sale = sold.Body.GetProperty("saleID").GetInt32();
        var line = await _s.SaleLineAsync(sale, _a);

        // The return screen's lookup offers the price that was actually paid.
        var lookup = await _api.GetAsync($"/api/Sales/sales/invoiceDetails/{sale}");
        Assert.Equal(90m, lookup.Body.EnumerateArray().First().GetProperty("unitPrice").GetDecimal());

        await AssertRejected(() => _s.TrySalesReturnAsync(sale, _a, line, _batch, 1, price: 100), "customer paid 90.00");

        var atPaidPrice = await _s.TrySalesReturnAsync(sale, _a, line, _batch, 1, price: 90);
        Assert.True(atPaidPrice.IsSuccess, atPaidPrice.ToString());
    }

    [Fact]
    public async Task A_return_total_that_disagrees_with_its_lines_is_refused()
    {
        var sold = await PostSaleAsync(subtotal: 100, discount: 0, vat: 0, paid: 0, lines: [(_a, 1, 100, 0)]);
        var sale = sold.Body.GetProperty("saleID").GetInt32();
        var line = await _s.SaleLineAsync(sale, _a);

        await AssertRejected(() => _api.PostAsync("/api/Sales/salesReturn", new
        {
            saleID = sale,
            returnDate = "2026-12-01T15:00:00",
            reason = "test",
            totalReturnAmount = 5000,
            customerID = _s.CustomerId,
            salesReturnDetails = new[] { new { productID = _a, quantity = 1, unitPrice = 100, grnid = _batch, salesDetailID = line } },
        }), "does not match the lines");
    }

    [Fact]
    public async Task Goods_go_back_to_the_supplier_at_no_more_than_their_purchase_price()
        => await AssertRejected(async () => await _s.TryPurchaseReturnAsync(_batch, _a, await _s.PurchaseLineAsync(_batch, _a), 1, price: 75), "bought it at 60.00");

    private Task<ApiResponse> PostSaleAsync(decimal subtotal, decimal discount, decimal vat, decimal paid,
        (int Product, decimal Qty, decimal Price, decimal DiscountPercent)[] lines, decimal? vatPercent = null)
        => _api.PostAsync("/api/Sales/sales", new
        {
            customerID = _s.CustomerId,
            subtotal,
            discount,
            vat,
            vatPercent,
            paidAmount = paid,
            paymentLedgerID = Scenario.CashLedger,
            saleDetails = lines.Select(l => new { productID = l.Product, quantity = l.Qty, unitPrice = l.Price, itemDiscount = l.DiscountPercent }),
            salesWiseGRNDetails = lines.GroupBy(l => l.Product).Select(g => new { productID = g.Key, purchaseID = _batch, salesQty = g.Sum(l => l.Qty) }),
        });

    private Task<ApiResponse> PostPurchaseAsync(decimal subtotal, decimal discount, decimal paid, params (int Product, decimal Qty, decimal Price)[] lines)
        => _api.PostAsync("/api/Purchase/purchase", new
        {
            supplierID = _s.SupplierId,
            purchaseDate = "2026-12-01T10:00:00",
            supplierInvoiceNo = "totals",
            subtotal,
            discount,
            vat = 0,
            paidAmount = paid,
            paymentLedgerID = paid > 0 ? Scenario.CashLedger : (int?)null,
            note = "totals test",
            purchaseDetails = lines.Select(l => new { productID = l.Product, quantity = l.Qty, unitPrice = l.Price }),
        });

    private async Task AssertRejected(Func<Task<ApiResponse>> post, string messageContains)
    {
        var before = await Db.SnapshotAsync();
        var res = await post();
        Assert.Equal(HttpStatusCode.BadRequest, res.Status);
        Assert.Contains(messageContains, res.Error, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(before, await Db.SnapshotAsync());
    }
}
