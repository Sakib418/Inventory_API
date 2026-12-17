using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using InventoryAPI.IntegrationTests.Infrastructure;

namespace InventoryAPI.IntegrationTests;

/// <summary>
/// The customer and supplier screens show each party's outstanding balance, which comes from the
/// ledger (the stored OutstandingBalance column is never maintained), and printed invoices do not
/// show the internal id they were looked up by.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class PartyBalanceTests(ApiFactory factory) : IAsyncLifetime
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

    private async Task<decimal> OutstandingAsync(string list, string idField, int id)
    {
        var res = await _api.GetAsync(list);
        Assert.Equal(HttpStatusCode.OK, res.Status);
        var row = res.Body.EnumerateArray().Single(r => r.GetProperty(idField).GetInt32() == id);
        return row.GetProperty("outstandingBalance").GetDecimal();
    }

    [Fact]
    public async Task A_customer_owes_the_unpaid_part_of_their_sales()
    {
        var a = await _s.ProductAsync("A");
        var batch = await _s.PurchaseAsync((a, 5, 10));
        var sold = await _s.TrySellAsync([(a, 2, 25)], [(a, batch, 2)], paid: 20);
        Assert.True(sold.Status is HttpStatusCode.OK or HttpStatusCode.Created, sold.ToString());

        Assert.Equal(30m, await OutstandingAsync("/api/Product/Customer", "customerID", _s.CustomerId));
    }

    [Fact]
    public async Task We_owe_a_supplier_the_unpaid_part_of_their_purchases()
    {
        var a = await _s.ProductAsync("A");
        Assert.Equal(HttpStatusCode.OK, (await _s.TryPaidPurchaseAsync(40, Scenario.CashLedger, (a, 10, 10))).Status);

        // Cr 100 for the purchase, Dr 40 for the payment: we owe 60 (it used to read -60).
        Assert.Equal(60m, await OutstandingAsync("/api/Product/suppliers", "supplierID", _s.SupplierId));
    }

    [Fact]
    public async Task A_new_customer_with_an_opening_balance_shows_it_before_any_sale()
    {
        var name = $"Opening-{Guid.NewGuid():N}"[..20];
        var created = await _api.PostAsync("/api/Product/Customer",
            new { customerName = name, phone = "0170000000", openingBalance = 500, createdBy = _s.UserId });
        Assert.True(created.Status is HttpStatusCode.OK or HttpStatusCode.Created, created.ToString());
        var id = await Db.ScalarAsync<int>("SELECT CustomerID FROM Customers WHERE CustomerName = @n", new { n = name });

        Assert.Equal(500m, await OutstandingAsync("/api/Product/Customer", "customerID", id));
    }

    [Fact]
    public async Task A_printed_invoice_does_not_show_the_sale_id_it_was_looked_up_by()
    {
        var a = await _s.ProductAsync("A");
        var batch = await _s.PurchaseAsync((a, 3, 10));
        var sale = await _s.SellAsync([(a, 1, 25)], [(a, batch, 1)]);

        using var http = factory.CreateClient();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _api.Token);
        var bytes = await http.GetByteArrayAsync($"/api/reports/export?reportName=SalesInvoice&format=word&SaleID={sale}");

        using var zip = new ZipArchive(new MemoryStream(bytes));
        using var reader = new StreamReader(zip.GetEntry("word/document.xml")!.Open());
        var xml = await reader.ReadToEndAsync();
        Assert.DoesNotContain("SaleID", xml);
    }
}
