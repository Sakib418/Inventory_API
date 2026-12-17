using InventoryAPI.IntegrationTests.Infrastructure;

namespace InventoryAPI.IntegrationTests;

/// <summary>Profit and loss, aging and the dashboard's monthly figures.</summary>
[Collection(ApiCollection.Name)]
public sealed class ReportCorrectnessTests(ApiFactory factory) : IAsyncLifetime
{
    private const int SalesIncome = 14, PurchaseAccount = 16, ShopRent = 1;

    private ApiClient _api = null!;
    private Scenario _s = null!;
    private Db Db => factory.Db;
    // "Today" is the shop's date as the database computes it (dbo.fn_BusinessNow(), UTC+06:00):
    // reports default their as-of date to it, whatever this machine's or the server's time zone.
    private DateTime _today;
    private string Today => _today.ToString("yyyy-MM-dd");
    private string DaysAgo(int days) => _today.AddDays(-days).ToString("yyyy-MM-dd");

    public async Task InitializeAsync()
    {
        _api = await ApiClient.LoginAsSuperAdminAsync(factory.CreateClient());
        _s = await Scenario.CreateAsync(_api, Db);
        _today = await Db.ScalarAsync<DateTime>("SELECT CAST(dbo.fn_BusinessNow() AS DATE)");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    /// <summary>
    /// Buy 10 at 60, sell 4 at 100, take 1 back, pay 50 rent. Profit: 400 - 100 - (4 - 1) x 60 - 50 = 70.
    /// The old report expensed the whole purchase and showed a loss of 350 (it also missed the rent).
    /// The database is shared, so the test measures the change its own postings make.
    /// </summary>
    [Fact]
    public async Task Profit_and_loss_charges_the_cost_of_what_was_sold_not_what_was_bought()
    {
        var before = await ProfitAndLossAsync();

        var a = await _s.ProductAsync("A");
        var batch = await _s.PurchaseAsync((a, 10, 60));
        var sale = await _s.SellAsync([(a, 4, 100)], [(a, batch, 4)]);
        Assert.True((await _s.TrySalesReturnAsync(sale, a, await _s.SaleLineAsync(sale, a), batch, 1, price: 100)).IsSuccess);
        Assert.True((await PostVoucherAsync(new { transDate = Today, transType = "Payment", refType = "Expense", refID = ShopRent,
            paymentMethod = "Cash", paymentLedger = Scenario.CashLedger, amount = 50, description = "rent" })).IsSuccess);

        var after = await ProfitAndLossAsync();
        decimal Delta(string line) => after.GetValueOrDefault(line) - before.GetValueOrDefault(line);

        Assert.Equal(400m, Delta("Sales Income"));
        Assert.Equal(-100m, Delta("Sales Return"));
        Assert.Equal(180m, Delta("Cost of Goods Sold"));
        Assert.Equal(120m, Delta("Gross Profit"));
        Assert.Equal(50m, Delta("Shop Rent"));
        Assert.Equal(70m, Delta("Net Profit"));
        Assert.DoesNotContain("Purchase", after.Keys);        // stock, not an expense of the period
        Assert.DoesNotContain("Purchase Return", after.Keys);
    }

    /// <summary>
    /// 1,000 invoiced 100 days ago, 500 ten days ago, 1,000 received today. Oldest first, the
    /// payment clears the old invoice: 500 is owed, all of it 0-30 days. The old report showed
    /// 1,000 in 90+ and -500 in 0-30.
    /// </summary>
    [Fact]
    public async Task Customer_aging_applies_payments_to_the_oldest_invoices_first()
    {
        await PostVoucherAsync(new { transDate = DaysAgo(100), transType = "Sales", refType = "Customer", refID = _s.CustomerId,
            paymentMethod = "Credit", amount = 1000, otherLedgerID = SalesIncome, description = "old invoice" });
        await PostVoucherAsync(new { transDate = DaysAgo(10), transType = "Sales", refType = "Customer", refID = _s.CustomerId,
            paymentMethod = "Credit", amount = 500, otherLedgerID = SalesIncome, description = "new invoice" });
        await PostVoucherAsync(new { transDate = Today, transType = "Receive", refType = "Customer", refID = _s.CustomerId,
            paymentMethod = "Cash", paymentLedger = Scenario.CashLedger, amount = 1000, description = "payment" });

        var row = await AgingRowAsync("Customer", _s.CustomerId);

        Assert.Equal(500m, row["b0"]);
        Assert.Equal(0m, row["b31"]);
        Assert.Equal(0m, row["b61"]);
        Assert.Equal(0m, row["b90"]);
        Assert.Equal(500m, row["Total"]);
    }

    [Fact]
    public async Task Supplier_aging_ages_what_we_still_owe_from_the_oldest_purchase()
    {
        await PostVoucherAsync(new { transDate = DaysAgo(75), transType = "Purchase", refType = "Supplier", refID = _s.SupplierId,
            paymentMethod = "Credit", amount = 800, otherLedgerID = PurchaseAccount, description = "old bill" });
        await PostVoucherAsync(new { transDate = DaysAgo(40), transType = "Purchase", refType = "Supplier", refID = _s.SupplierId,
            paymentMethod = "Credit", amount = 300, otherLedgerID = PurchaseAccount, description = "newer bill" });
        await PostVoucherAsync(new { transDate = Today, transType = "Payment", refType = "Supplier", refID = _s.SupplierId,
            paymentMethod = "Cash", paymentLedger = Scenario.CashLedger, amount = 500, description = "part payment" });

        var row = await AgingRowAsync("Supplier", _s.SupplierId);

        Assert.Equal(300m, row["b61"]);   // what is left of the 75-day-old bill
        Assert.Equal(300m, row["b31"]);   // the 40-day-old bill, untouched
        Assert.Equal(0m, row["b0"]);
        Assert.Equal(600m, row["Total"]);
        Assert.Equal(row["Total"], (decimal)row["b0"]! + (decimal)row["b31"]! + (decimal)row["b61"]! + (decimal)row["b90"]!);
    }

    [Fact]
    public async Task Dashboard_monthly_sales_count_only_this_year()
    {
        var a = await _s.ProductAsync("A");
        var batch = await _s.PurchaseAsync((a, 5, 50));
        var before = await MonthlySalesAsync();

        var sale = await _s.SellAsync([(a, 1, 70)], [(a, batch, 1)]);
        Assert.Equal(before + 70m, await MonthlySalesAsync());

        // The same sale a year earlier (same month) must not count as this month.
        await Db.ScalarAsync<int>("UPDATE Sales SET SaleDate = DATEADD(YEAR, -1, SaleDate) WHERE SaleID = @sale; SELECT 0", new { sale });
        Assert.Equal(before, await MonthlySalesAsync());
    }

    private Task<ApiResponse> PostVoucherAsync(object voucher) => _api.PostAsync("/api/AccountTransaction/accountTransaction", voucher);

    private async Task<Dictionary<string, decimal>> ProfitAndLossAsync()
    {
        var rows = await Db.RowsAsync("""
            CREATE TABLE #pl (Company nvarchar(200), Addr nvarchar(max), Section nvarchar(50), LedgerName nvarchar(200), Amount decimal(18,2));
            INSERT #pl EXEC dbo.usp_GetProfitAndLoss;
            SELECT LedgerName, Amount FROM #pl;
            """);
        return rows.ToDictionary(r => (string)r["LedgerName"]!, r => (decimal)r["Amount"]!);
    }

    private async Task<Dictionary<string, object?>> AgingRowAsync(string refType, int refId)
    {
        var rows = await Db.RowsAsync("""
            CREATE TABLE #ag (Company nvarchar(200), Addr nvarchar(max), RefID int, RefName nvarchar(200), OpeningBalance decimal(18,2),
                              b0 decimal(18,2), b31 decimal(18,2), b61 decimal(18,2), b90 decimal(18,2), Total decimal(18,2));
            INSERT #ag EXEC dbo.usp_GetAgingReport @refType;
            SELECT * FROM #ag WHERE RefID = @refId;
            """, new { refType, refId });
        return Assert.Single(rows);
    }

    private async Task<decimal> MonthlySalesAsync()
        => (await _api.GetAsync("/api/Menus/dashboard")).Body.GetProperty("monthlySales").GetDecimal();
}
