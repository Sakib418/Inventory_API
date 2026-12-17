using System.Net;
using InventoryAPI.IntegrationTests.Infrastructure;

namespace InventoryAPI.IntegrationTests;

/// <summary>The double-entry rows a purchase writes to AccountTransactions.</summary>
[Collection(ApiCollection.Name)]
public sealed class LedgerTests(ApiFactory factory) : IAsyncLifetime
{
    private const int PurchaseAccount = 16;       // "Purchase" in the seeded chart of accounts
    private const int PurchaseReturnAccount = 17; // "Purchase Return"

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
    public async Task A_credit_purchase_debits_the_purchase_account_and_credits_the_supplier()
    {
        var a = await _s.ProductAsync("A");
        var purchase = await _s.PurchaseAsync((a, 10, 100));

        var rows = await RowsForPurchaseAsync(purchase);

        Assert.Equal(2, rows.Count);
        Assert.Contains(rows, r => (string)r["RefType"]! == "GL" && (int)r["RefID"]! == PurchaseAccount && Dr(r) && Amount(r) == 1000);
        Assert.Contains(rows, r => (string)r["RefType"]! == "Supplier" && (int)r["RefID"]! == _s.SupplierId && Cr(r) && Amount(r) == 1000);
        Assert.DoesNotContain(rows, r => (string)r["RefType"]! == "GL" && (int)r["RefID"]! == PurchaseReturnAccount);
        Assert.Equal(1000, await SupplierOwedAsync());
    }

    [Fact]
    public async Task A_paid_purchase_posts_the_payment_from_the_chosen_ledger()
    {
        var a = await _s.ProductAsync("A");
        var res = await _s.TryPaidPurchaseAsync(600, Scenario.CashLedger, (a, 10, 100));
        Assert.True(res.IsSuccess, res.ToString());

        var payment = await Db.RowsAsync("""
            SELECT RefType, RefID, DrCrType, Amount FROM AccountTransactions
            WHERE TransType = 'Payment' AND Description LIKE '%' + (SELECT InvoiceNo FROM Purchases WHERE PurchaseID = @id)
            """, new { id = res.Body.GetInt32() });

        Assert.Equal(2, payment.Count);
        Assert.Contains(payment, r => (string)r["RefType"]! == "Supplier" && (int)r["RefID"]! == _s.SupplierId && Dr(r) && Amount(r) == 600);
        Assert.Contains(payment, r => (string)r["RefType"]! == "GL" && (int)r["RefID"]! == Scenario.CashLedger && Cr(r) && Amount(r) == 600);
        Assert.Equal(400, await SupplierOwedAsync()); // was 1000: the payment never reached the ledger
    }

    [Fact]
    public async Task A_paid_purchase_without_a_payment_ledger_is_refused_and_writes_nothing()
    {
        var a = await _s.ProductAsync("A");
        var before = await Db.SnapshotAsync();

        var res = await _s.TryPaidPurchaseAsync(600, null, (a, 10, 100));

        Assert.Equal(HttpStatusCode.BadRequest, res.Status);
        Assert.Contains("ledger", res.Error, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(before, await Db.SnapshotAsync());
    }

    [Fact]
    public async Task Purchase_ledger_rows_record_the_authenticated_user_and_balance()
    {
        var a = await _s.ProductAsync("A");
        var purchase = await _s.PurchaseAsync((a, 3, 50));

        var rows = await RowsForPurchaseAsync(purchase);
        Assert.All(rows, r => Assert.Equal(_s.UserId, (string)r["UserID"]!, ignoreCase: true));

        var imbalance = await Db.ScalarAsync<decimal>(
            "SELECT SUM(CASE WHEN DrCrType = 'Dr' THEN Amount ELSE -Amount END) FROM AccountTransactions");
        Assert.Equal(0, imbalance);
    }

    private Task<List<Dictionary<string, object?>>> RowsForPurchaseAsync(int purchaseId) => Db.RowsAsync("""
        SELECT RefType, RefID, DrCrType, Amount, UserID FROM AccountTransactions
        WHERE TransType = 'Purchase' AND Description = 'Purchase Invoice ' + (SELECT InvoiceNo FROM Purchases WHERE PurchaseID = @purchaseId)
        """, new { purchaseId });

    /// <summary>What we owe this scenario's supplier: credits minus debits on its account.</summary>
    private Task<decimal> SupplierOwedAsync() => Db.ScalarAsync<decimal>("""
        SELECT ISNULL(SUM(CASE WHEN DrCrType = 'Cr' THEN Amount ELSE -Amount END), 0)
        FROM AccountTransactions WHERE RefType = 'Supplier' AND RefID = @supplierId
        """, new { supplierId = _s.SupplierId });

    private static bool Dr(Dictionary<string, object?> r) => (string)r["DrCrType"]! == "Dr";
    private static bool Cr(Dictionary<string, object?> r) => (string)r["DrCrType"]! == "Cr";
    private static decimal Amount(Dictionary<string, object?> r) => (decimal)r["Amount"]!;
}
