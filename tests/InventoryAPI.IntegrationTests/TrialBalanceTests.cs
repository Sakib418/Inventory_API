using System.Net;
using InventoryAPI.IntegrationTests.Infrastructure;

namespace InventoryAPI.IntegrationTests;

/// <summary>usp_GetTrialBalance and the dashboard's outstanding dues.</summary>
[Collection(ApiCollection.Name)]
public sealed class TrialBalanceTests(ApiFactory factory) : IAsyncLifetime
{
    private const int ShopRent = 1;  // an Expense ledger in the seeded chart of accounts

    private ApiClient _api = null!;
    private Scenario _s = null!;
    private Db Db => factory.Db;

    /// <summary>
    /// Every kind of posting: a part-paid purchase, a part-paid sale, a sales return, a purchase
    /// return and a manual expense payment (RefType 'Expense', which the old report dropped).
    /// </summary>
    public async Task InitializeAsync()
    {
        _api = await ApiClient.LoginAsSuperAdminAsync(factory.CreateClient());
        _s = await Scenario.CreateAsync(_api, Db);

        var a = await _s.ProductAsync("A");
        var bought = await _s.TryPaidPurchaseAsync(300, Scenario.CashLedger, (a, 10, 100));
        Assert.True(bought.IsSuccess, bought.ToString());
        var batch = bought.Body.GetInt32();

        var sold = await _s.TrySellAsync([(a, 4, 150)], [(a, batch, 4)], paid: 200);
        Assert.True(sold.IsSuccess, sold.ToString());
        var sale = sold.Body.GetProperty("saleID").GetInt32();

        Assert.True((await _s.TrySalesReturnAsync(sale, a, await _s.SaleLineAsync(sale, a), batch, 1)).IsSuccess);
        Assert.True((await _s.TryPurchaseReturnAsync(batch, a, await _s.PurchaseLineAsync(batch, a), 2)).IsSuccess);

        var rent = await _api.PostAsync("/api/AccountTransaction/accountTransaction", new
        {
            transDate = "2026-12-01",
            transType = "Payment",
            refType = "Expense",
            refID = ShopRent,
            paymentMethod = "Cash",
            paymentLedger = Scenario.CashLedger,
            amount = 500,
            description = "December rent",
        });
        Assert.True(rent.IsSuccess, rent.ToString());
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Totals_agree_and_every_leg_is_on_an_account()
    {
        var rows = await TrialBalanceAsync();
        var total = rows.Single(r => (string)r["LedgerType"]! == "TOTAL");
        var accounts = rows.Where(r => (string)r["LedgerType"]! != "TOTAL").ToList();

        Assert.True((decimal)total["Debit"]! > 0);
        Assert.Equal((decimal)total["Debit"]!, (decimal)total["Credit"]!);
        Assert.Equal((decimal)total["Debit"]!, accounts.Sum(r => (decimal)r["Debit"]!));
        Assert.Equal((decimal)total["Credit"]!, accounts.Sum(r => (decimal)r["Credit"]!));
        Assert.DoesNotContain(accounts, r => (string)r["LedgerType"]! == "Suspense");
        Assert.All(accounts, r => Assert.True((decimal)r["Debit"]! == 0 || (decimal)r["Credit"]! == 0, "a net balance sits in one column"));
    }

    [Fact]
    public async Task Receivables_and_payables_appear_as_control_lines()
    {
        var rows = await TrialBalanceAsync();
        var customersNet = await NetAsync("RefType = 'Customer'");
        var suppliersNet = await NetAsync("RefType = 'Supplier'");

        var receivable = rows.Single(r => (string)r["LedgerName"]! == "Accounts Receivable (Customers)");
        var payable = rows.Single(r => (string)r["LedgerName"]! == "Accounts Payable (Suppliers)");

        Assert.Equal(Math.Max(customersNet, 0), (decimal)receivable["Debit"]!);
        Assert.Equal(Math.Max(-suppliersNet, 0), (decimal)payable["Credit"]!);
    }

    [Fact]
    public async Task A_manual_expense_voucher_lands_on_its_expense_account()
    {
        var rows = await TrialBalanceAsync();
        var rent = rows.Single(r => r["LedgerID"] is int id && id == ShopRent);
        Assert.True((decimal)rent["Debit"]! >= 500);
    }

    [Fact]
    public async Task Dashboard_supplier_due_is_what_we_owe()
    {
        var expected = await Db.ScalarAsync<decimal>("""
            SELECT ISNULL(SUM(CASE WHEN owed > 0 THEN owed ELSE 0 END), 0) FROM (
                SELECT ISNULL(s.OpeningBalance, 0)
                     + ISNULL(SUM(CASE WHEN t.DrCrType = 'Cr' THEN t.Amount ELSE -t.Amount END), 0) AS owed
                FROM Suppliers s
                LEFT JOIN AccountTransactions t ON t.RefType = 'Supplier' AND t.RefID = s.SupplierID
                GROUP BY s.SupplierID, s.OpeningBalance) x
            """);

        var dashboard = await _api.GetAsync("/api/Menus/dashboard");

        Assert.Equal(HttpStatusCode.OK, dashboard.Status);
        Assert.True(expected > 0); // this test's supplier is owed 1000 - 300 - 200 returned
        Assert.Equal(expected, dashboard.Body.GetProperty("totalSupplierDue").GetDecimal());
    }

    [Fact]
    public async Task The_trial_balance_report_still_renders()
    {
        var res = await _api.GetAsync("/api/reports/export?reportName=TrialBalance&format=excel");
        Assert.Equal(HttpStatusCode.OK, res.Status);
    }

    private Task<List<Dictionary<string, object?>>> TrialBalanceAsync() => Db.RowsAsync("EXEC dbo.usp_GetTrialBalance");

    private Task<decimal> NetAsync(string where) => Db.ScalarAsync<decimal>(
        $"SELECT ISNULL(SUM(CASE WHEN DrCrType = 'Dr' THEN Amount ELSE -Amount END), 0) FROM AccountTransactions WHERE {where}");
}
