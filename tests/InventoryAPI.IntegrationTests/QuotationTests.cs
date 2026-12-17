using System.Net;
using InventoryAPI.IntegrationTests.Infrastructure;

namespace InventoryAPI.IntegrationTests;

/// <summary>
/// Quotation numbers (ETQ-MM-yyyy-0001) come from usp_NextDocumentNumber, like invoices: unique
/// under concurrency and continuing from numbers already issued. Header and lines save together.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class QuotationTests(ApiFactory factory) : IAsyncLifetime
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

    private Task<ApiResponse> QuoteAsync(string date, params object[] lines) => _api.PostAsync("/api/Quotation/create", new
    {
        customerID = _s.CustomerId,
        quotationDate = date,
        totalAmount = 200,
        vatPercent = 0,
        grandTotal = 200,
        isSendMail = false,
        quotationDetails = lines,
    });

    private static object Line(int product, decimal netAmount = 200) =>
        new { productID = product, quantity = 2, unitPrice = 100, netAmount };

    private static int Serial(string no) => int.Parse(no[(no.LastIndexOf('-') + 1)..]);

    [Fact]
    public async Task Concurrent_quotations_all_get_unique_consecutive_numbers()
    {
        var a = await _s.ProductAsync("A");

        var attempts = await Task.WhenAll(Enumerable.Range(0, 15).Select(_ => QuoteAsync("2026-12-02T10:00:00", Line(a))));

        Assert.All(attempts, r => Assert.True(r.IsSuccess, r.ToString()));
        var numbers = attempts.Select(r => r.Body.GetProperty("quotationNo").GetString()!).ToArray();
        Assert.All(numbers, n => Assert.StartsWith("ETQ-12-2026-", n));
        var serials = numbers.Select(Serial).ToArray();
        Assert.Equal(serials.Length, serials.Distinct().Count());
        Assert.Equal(serials.Length, serials.Max() - serials.Min() + 1); // no gaps

        // The returned number is the one saved.
        var id = attempts[0].Body.GetProperty("quotationHeaderId").GetInt32();
        Assert.Equal(numbers[0], await Db.ScalarAsync<string>("SELECT QuotationNo FROM QuotationHeader WHERE QuotationHeaderID = @id", new { id }));
    }

    /// <summary>Production holds quotations numbered by the old C# code, with no counter row.</summary>
    [Fact]
    public async Task Numbering_continues_from_quotations_issued_before_the_counter_existed()
    {
        var a = await _s.ProductAsync("A");
        await Db.ScalarAsync<int>("""
            INSERT INTO QuotationHeader (QuotationNo, CustomerID, QuotationDate, TotalAmount, VatPercent, GrandTotal)
            VALUES ('ETQ-03-2019-0041', @c, '2019-03-10', 0, 0, 0);
            SELECT 1;
            """, new { c = _s.CustomerId });

        var created = await QuoteAsync("2019-03-15T10:00:00", Line(a));

        Assert.True(created.IsSuccess, created.ToString());
        Assert.Equal("ETQ-03-2019-0042", created.Body.GetProperty("quotationNo").GetString());
    }

    [Fact]
    public async Task A_quotation_whose_line_fails_leaves_nothing_behind()
    {
        var a = await _s.ProductAsync("A");
        var before = await Db.ScalarAsync<int>("SELECT COUNT(*) FROM QuotationHeader WHERE CustomerID = @c", new { c = _s.CustomerId });

        // The second line passes the money checks (net 0 at price 0) but its quantity does not fit
        // DECIMAL(18,2), so it fails in the database after the header is written.
        var res = await QuoteAsync("2026-12-02T10:00:00", Line(a),
            new { productID = a, quantity = 1e17m, unitPrice = 0m, netAmount = 0m });

        Assert.False(res.IsSuccess, res.ToString());
        Assert.Equal(before, await Db.ScalarAsync<int>("SELECT COUNT(*) FROM QuotationHeader WHERE CustomerID = @c", new { c = _s.CustomerId }));
    }

    private Task<ApiResponse> QuoteWithTotalsAsync(decimal total, decimal vatPercent, decimal grand, params object[] lines)
        => _api.PostAsync("/api/Quotation/create", new
        {
            customerID = _s.CustomerId,
            quotationDate = "2026-12-02T10:00:00",
            totalAmount = total,
            vatPercent,
            grandTotal = grand,
            isSendMail = false,
            quotationDetails = lines,
        });

    private static object PricedLine(int product, decimal qty, decimal price, decimal net) =>
        new { productID = product, quantity = qty, unitPrice = price, netAmount = net };

    /// <summary>What the quotation form sends: unrounded floating-point sums, VAT 7.5%.</summary>
    [Fact]
    public async Task Totals_are_stored_as_the_lines_add_up_rounded_to_the_cent()
    {
        var a = await _s.ProductAsync("A");
        var b = await _s.ProductAsync("B");

        var res = await QuoteWithTotalsAsync(3 * 33.33m + 0.5m * 19.99m, 7.5m, (3 * 33.33m + 0.5m * 19.99m) * 1.075m,
            PricedLine(a, 3, 33.33m, 99.99m), PricedLine(b, 0.5m, 19.99m, 9.995m));

        Assert.True(res.IsSuccess, res.ToString());
        var id = res.Body.GetProperty("quotationHeaderId").GetInt32();
        var header = (await Db.RowsAsync("SELECT TotalAmount, GrandTotal FROM QuotationHeader WHERE QuotationHeaderID = @id", new { id })).Single();
        Assert.Equal(109.99m, (decimal)header["TotalAmount"]!);   // 99.99 + 10.00 (9.995 rounds up)
        Assert.Equal(118.24m, (decimal)header["GrandTotal"]!);    // 109.99 + 8.25 VAT (8.24925)
        Assert.Equal(10.00m, await Db.ScalarAsync<decimal>(
            "SELECT NetAmount FROM QuotationDetails WHERE QuotationHeaderID = @id AND ProductID = @b", new { id, b }));
    }

    [Theory]
    [InlineData(250, 0, 250, 200, "net amount")]   // a line claiming more than qty × price
    [InlineData(150, 0, 150, 100, "Total")]        // a header total the lines don't support
    [InlineData(100, 5, 100, 100, "Grand total")]  // VAT left out of the grand total
    [InlineData(100, 150, 250, 100, "VAT")]        // VAT outside 0–100 %
    public async Task A_quotation_whose_totals_the_lines_dont_support_is_rejected(
        decimal total, decimal vatPercent, decimal grand, decimal lineNet, string reason)
    {
        var a = await _s.ProductAsync("A");
        var before = await Db.ScalarAsync<int>("SELECT COUNT(*) FROM QuotationHeader WHERE CustomerID = @c", new { c = _s.CustomerId });

        var res = await QuoteWithTotalsAsync(total, vatPercent, grand, PricedLine(a, 2, 50, lineNet));

        Assert.Equal(HttpStatusCode.BadRequest, res.Status);
        Assert.Contains(reason, res.Error);
        Assert.Equal(before, await Db.ScalarAsync<int>("SELECT COUNT(*) FROM QuotationHeader WHERE CustomerID = @c", new { c = _s.CustomerId }));
    }

    [Fact]
    public async Task A_quotation_without_lines_is_rejected_with_the_reason()
    {
        var res = await QuoteAsync("2026-12-02T10:00:00");

        Assert.Equal(HttpStatusCode.BadRequest, res.Status);
        Assert.Contains("at least one line", res.Error);
    }
}
