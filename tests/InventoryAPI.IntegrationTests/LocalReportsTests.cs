using System.Net;
using InventoryAPI.IntegrationTests.Infrastructure;

namespace InventoryAPI.IntegrationTests;

/// <summary>
/// Every report is generated in-process by /api/reports/export; there is no report server. These
/// are the reports the frontend's report screens, the POS invoice and the quotation PDF request.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class LocalReportsTests(ApiFactory factory) : IAsyncLifetime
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

    [Theory]
    [InlineData("StockDetails", "")]
    [InlineData("StockMovement", "")]
    [InlineData("Aging", "&RefType=Customer")]
    [InlineData("Aging", "&RefType=Supplier")]
    [InlineData("LedgerBalance", "&AsOnDate=2026-12-31")]
    [InlineData("Ledger", "&RefType=Customer&RefID=1&FromDate=2026-01-01&ToDate=2026-12-31")]
    [InlineData("ProfitAndLoss", "&FromDate=2026-01-01&ToDate=2026-12-31")]
    [InlineData("TrialBalance", "&FromDate=2026-01-01&ToDate=2026-12-31")]
    [InlineData("PurchaseDetails", "&FromDate=2026-01-01&ToDate=2026-12-31")]
    [InlineData("SalesDetails", "&FromDate=2026-01-01&ToDate=2026-12-31")]
    public async Task Every_report_screen_report_renders_as_excel_and_pdf(string report, string parameters)
    {
        foreach (var format in new[] { "excel", "pdf" })
        {
            var res = await _api.GetAsync($"/api/reports/export?reportName={report}&format={format}{parameters}");
            Assert.True(res.Status == HttpStatusCode.OK, $"{report} ({format}): {res}");
        }
    }

    /// <summary>The POS opens the invoice right after a sale, when all it knows is the SaleID.</summary>
    [Fact]
    public async Task The_sales_invoice_can_be_printed_by_sale_id()
    {
        var a = await _s.ProductAsync("A");
        var batch = await _s.PurchaseAsync((a, 3, 10));
        var sale = await _s.SellAsync([(a, 1, 25)], [(a, batch, 1)]);

        var pdf = await _api.GetAsync($"/api/reports/export?reportName=SalesInvoice&format=pdf&SaleID={sale}");

        Assert.Equal(HttpStatusCode.OK, pdf.Status);
        Assert.StartsWith("%PDF", pdf.Raw);
    }

    [Fact]
    public async Task A_quotation_prints_as_a_pdf()
    {
        var a = await _s.ProductAsync("A");
        var created = await _api.PostAsync("/api/Quotation/create", new
        {
            customerID = _s.CustomerId,
            quotationDate = "2026-12-01T10:00:00",
            totalAmount = 200,
            vatPercent = 5,
            grandTotal = 210,
            isSendMail = false,
            quotationDetails = new[] { new { productID = a, quantity = 2, unitPrice = 100, netAmount = 200 } },
        });
        Assert.True(created.IsSuccess, created.ToString());
        var id = created.Body.GetProperty("quotationHeaderId").GetInt32();

        var pdf = await _api.GetAsync($"/api/reports/export?reportName=Quotation&format=pdf&QuotationHeaderID={id}");

        Assert.Equal(HttpStatusCode.OK, pdf.Status);
        Assert.StartsWith("%PDF", pdf.Raw);
    }

    [Fact]
    public async Task A_report_rejecting_its_parameters_is_a_400_with_the_reason()
    {
        var res = await _api.GetAsync("/api/reports/export?reportName=Aging&format=pdf&RefType=Nobody");

        Assert.Equal(HttpStatusCode.BadRequest, res.Status); // was a 500 with the raw SQL error
        Assert.Contains("RefType", res.Error);
    }

    [Fact]
    public async Task There_is_no_SSRS_endpoint_any_more()
        => Assert.Equal(HttpStatusCode.NotFound, (await _api.GetAsync("/api/reports/download?reportName=RptStockReport&format=PDF")).Status);
}
