using System.Net;
using System.Text.RegularExpressions;
using InventoryAPI.IntegrationTests.Infrastructure;

namespace InventoryAPI.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class QuickFixTests(ApiFactory factory) : IAsyncLifetime
{
    private const int ShopRent = 1, Bank = 10, MobileBanking = 12;

    private ApiClient _api = null!;
    private Scenario _s = null!;
    private int _a, _batch;
    private Db Db => factory.Db;

    public async Task InitializeAsync()
    {
        _api = await ApiClient.LoginAsSuperAdminAsync(factory.CreateClient());
        _s = await Scenario.CreateAsync(_api, Db);
        _a = await _s.ProductAsync("A");
        _batch = await _s.PurchaseAsync((_a, 20, 50));
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Theory]
    [InlineData("/dashboard/report/purchases-history")]
    [InlineData("/dashboard/report/sales-report")]
    public async Task Sidebar_report_links_point_at_real_pages(string url)
    {
        Assert.Equal(1, await Db.ScalarAsync<int>("SELECT COUNT(*) FROM Menus WHERE Url = @url", new { url }));
        Assert.Equal(0, await Db.ScalarAsync<int>(
            "SELECT COUNT(*) FROM Menus WHERE Url IN ('/dashboard/purchases-history', '/dashboard/sales-report')"));
    }

    [Fact]
    public async Task The_paid_into_picker_lists_only_cash_bank_and_mobile_ledgers()
    {
        var res = await _api.GetAsync("/api/AccountTransaction/paymentLedger/cash-bank");

        Assert.Equal(HttpStatusCode.OK, res.Status);
        var ledgers = res.Body.EnumerateArray().Select(l => (Id: l.GetProperty("ledgerID").GetInt32(), Type: l.GetProperty("ledgerType").GetString())).ToList();
        Assert.Contains(ledgers, l => l.Id == Scenario.CashLedger);
        Assert.Contains(ledgers, l => l.Id == Bank);
        Assert.DoesNotContain(ledgers, l => l.Id == ShopRent);
        Assert.All(ledgers, l => Assert.Equal("Asset", l.Type));
    }

    [Fact]
    public async Task A_sale_cannot_be_paid_into_an_expense_ledger()
    {
        var before = await Db.SnapshotAsync();
        var res = await _s.TrySellAsync([(_a, 1, 80)], [(_a, _batch, 1)], paid: 80, ledger: ShopRent);

        Assert.Equal(HttpStatusCode.BadRequest, res.Status);
        Assert.Equal(before, await Db.SnapshotAsync());
    }

    [Fact]
    public async Task A_purchase_cannot_be_paid_from_an_expense_ledger()
    {
        var before = await Db.SnapshotAsync();
        var res = await _s.TryPaidPurchaseAsync(100, ShopRent, (_a, 1, 100));

        Assert.Equal(HttpStatusCode.BadRequest, res.Status);
        Assert.Equal(before, await Db.SnapshotAsync());
    }

    [Theory]
    [InlineData(Scenario.CashLedger, "Cash")]
    [InlineData(Bank, "BankTransfer")]
    [InlineData(MobileBanking, "MobileBanking")]
    public async Task A_sale_receipt_records_how_the_money_came_in(int ledger, string method)
    {
        var res = await _s.TrySellAsync([(_a, 1, 80)], [(_a, _batch, 1)], paid: 80, ledger: ledger);
        Assert.True(res.IsSuccess, res.ToString());

        Assert.Equal(method, await Db.ScalarAsync<string>("""
            SELECT TOP 1 PaymentMethod FROM AccountTransactions
            WHERE TransType = 'Receive' AND Description LIKE '%' + (SELECT InvoiceNo FROM Sales WHERE SaleID = @id)
            """, new { id = res.Body.GetProperty("saleID").GetInt32() }));
    }

    [Fact]
    public async Task A_purchase_payment_records_how_the_money_went_out()
    {
        var res = await _s.TryPaidPurchaseAsync(100, MobileBanking, (_a, 1, 100));
        Assert.True(res.IsSuccess, res.ToString());

        Assert.Equal("MobileBanking", await Db.ScalarAsync<string>("""
            SELECT TOP 1 PaymentMethod FROM AccountTransactions
            WHERE TransType = 'Payment' AND Description LIKE '%' + (SELECT InvoiceNo FROM Purchases WHERE PurchaseID = @id)
            """, new { id = res.Body.GetInt32() }));
    }

    [Fact]
    public async Task The_seeded_chart_of_accounts_holds_no_account_or_phone_numbers()
    {
        var names = (await Db.RowsAsync("SELECT LedgerName FROM GeneralLedger")).Select(r => (string)r["LedgerName"]!);
        Assert.DoesNotContain(names, n => Regex.IsMatch(n, @"\d{6,}"));
    }
}
