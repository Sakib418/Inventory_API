using System.IO.Compression;
using System.Net.Http.Headers;
using InventoryAPI.IntegrationTests.Infrastructure;

namespace InventoryAPI.IntegrationTests;

/// <summary>
/// Report contents found wrong by rendering every report: returns credited to the wrong sale,
/// lines repeated per batch, the last day missing, an invoice balance counting later entries,
/// stock statuses, and the wording of the header line.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class ReportFixesTests(ApiFactory factory) : IAsyncLifetime
{
    private ApiClient _api = null!;
    private Scenario _s = null!;
    private Db Db => factory.Db;
    private string _today = "";

    public async Task InitializeAsync()
    {
        _api = await ApiClient.LoginAsSuperAdminAsync(factory.CreateClient());
        _s = await Scenario.CreateAsync(_api, Db);
        _today = (await Db.ScalarAsync<DateTime>("SELECT CAST(dbo.fn_BusinessNow() AS DATE)")).ToString("yyyy-MM-dd");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private Task<List<Dictionary<string, object?>>> SalesDetailsAsync(int productId) => Db.RowsAsync("""
        DECLARE @r TABLE (Company nvarchar(200), Comapny_Address nvarchar(max), SaleDate datetime, CustomerName nvarchar(200),
            InvoiceNo nvarchar(50), ProductDescription nvarchar(500), Model nvarchar(200), Size nvarchar(200), Code nvarchar(100),
            GRNNo nvarchar(max), Quantity decimal(18,2), UnitPrice decimal(18,2), ItemDiscount decimal(18,2), LineTotal decimal(18,2),
            ReturnQty decimal(18,2), ReturnAmount decimal(18,2), NetQty decimal(18,2), NetAmount decimal(18,2));
        INSERT INTO @r EXEC dbo.usp_GetSalesDetailsReport @FromDate = @d, @ToDate = @d;
        SELECT r.* FROM @r r JOIN Products p ON p.ProductDescription = r.ProductDescription WHERE p.ProductID = @productId
        ORDER BY r.InvoiceNo;
        """, new { d = _today, productId });

    /// <summary>The ToDate is today: sales made after midnight used to be left out.</summary>
    [Fact]
    public async Task Sales_details_credit_returns_to_their_own_line_and_print_each_line_once()
    {
        var a = await _s.ProductAsync("A");
        var b1 = await _s.PurchaseAsync((a, 5, 100));
        var b2 = await _s.PurchaseAsync((a, 5, 100));
        var first = await _s.SellAsync([(a, 2, 150)], [(a, b1, 2)]);
        var split = await _s.SellAsync([(a, 4, 150)], [(a, b1, 3), (a, b2, 1)]); // one line, two batches
        var ret = await _s.TrySalesReturnAsync(first, a, await _s.SaleLineAsync(first, a), b1, 1);
        Assert.True(ret.IsSuccess, ret.ToString());

        var rows = await SalesDetailsAsync(a);

        Assert.Equal(2, rows.Count);                                  // the split line is not repeated
        Assert.Equal(1m, (decimal)rows[0]["ReturnQty"]!);             // the return is on the sale it was made against
        Assert.Equal(0m, (decimal)rows[1]["ReturnQty"]!);             // ...and nowhere else
        Assert.Equal(4m, (decimal)rows[1]["Quantity"]!);
        Assert.Contains(",", (string)rows[1]["GRNNo"]!);              // both batches named on the one line
    }

    [Fact]
    public async Task An_invoice_balance_counts_only_what_was_posted_before_it()
    {
        var a = await _s.ProductAsync("A");
        var batch = await _s.PurchaseAsync((a, 5, 100));
        var first = await _s.SellAsync([(a, 1, 100)], [(a, batch, 1)]);   // unpaid 100
        var second = await _s.SellAsync([(a, 1, 50)], [(a, batch, 1)]);   // unpaid 50, same day

        decimal Outstanding(List<Dictionary<string, object?>> rows) => (decimal)rows[0]["TotalOutstanding"]!;
        Assert.Equal(100m, Outstanding(await Db.RowsAsync("EXEC dbo.usp_GetInvoiceReport @SaleID = @id", new { id = first })));
        Assert.Equal(150m, Outstanding(await Db.RowsAsync("EXEC dbo.usp_GetInvoiceReport @SaleID = @id", new { id = second })));
    }

    [Fact]
    public async Task A_sold_out_product_shows_out_of_stock_even_without_a_reorder_level()
    {
        var a = await _s.ProductAsync("A");
        var batch = await _s.PurchaseAsync((a, 2, 100));
        await _s.SellAsync([(a, 2, 150)], [(a, batch, 2)]);

        var status = await Db.RowsAsync("""
            DECLARE @r TABLE (Company nvarchar(200), Comapny_Address nvarchar(max), ProductID int, ProductDescription nvarchar(500),
                ReorderLevel int, PurchaseID int, PurchaseInvoiceNo nvarchar(50), PurchaseDate datetime, TotalPurchaseQty decimal(18,2),
                TotalPurchaseReturnQty decimal(18,2), TotalSalesQty decimal(18,2), TotalSalesReturnQty decimal(18,2), SIH decimal(18,2),
                ProductInHand decimal(18,2), ROLStatus varchar(20));
            INSERT INTO @r EXEC dbo.usp_GetStockDetailsReport;
            SELECT ROLStatus, SIH FROM @r WHERE ProductID = @a;
            """, new { a });

        Assert.Equal("OUT OF STOCK", (string)status.Single()["ROLStatus"]!); // was "IN STOCK": 0 >= reorder level 0
    }

    private async Task<string> WordTextAsync(string query)
    {
        using var http = factory.CreateClient();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _api.Token);
        var bytes = await http.GetByteArrayAsync($"/api/reports/export?format=word&{query}");
        using var zip = new ZipArchive(new MemoryStream(bytes));
        using var reader = new StreamReader(zip.GetEntry("word/document.xml")!.Open());
        return System.Text.RegularExpressions.Regex.Replace(await reader.ReadToEndAsync(), "<[^>]+>", "");
    }

    [Fact]
    public async Task The_header_line_is_worded_for_readers()
    {
        var tb = await WordTextAsync("reportName=TrialBalance&FromDate=2026-01-01&ToDate=2026-12-31");
        Assert.Contains("Period: 01-Jan-2026 to 31-Dec-2026", tb);
        Assert.DoesNotContain("FromDate", tb);
        Assert.DoesNotContain("*** TOTAL ***", tb);

        var ledger = await WordTextAsync($"reportName=Ledger&RefType=Customer&RefID={_s.CustomerId}&FromDate=2026-01-01&ToDate=2026-12-31");
        Assert.Contains("Account: Cust-", ledger);   // whose ledger it is
        Assert.Contains("Party: Customers", ledger);
        Assert.DoesNotContain("RefID", ledger);

        var aging = await WordTextAsync("reportName=Aging&RefType=Customer");
        Assert.Contains("0 - 30 Days", aging);
        Assert.DoesNotContain("Dyes", aging);
    }
}
