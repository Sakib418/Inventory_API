using System.Net;
using InventoryAPI.IntegrationTests.Infrastructure;

namespace InventoryAPI.IntegrationTests;

/// <summary>
/// Deleting a sale, purchase or purchase return (Admin only) puts stock back and reverses every
/// ledger voucher the document posted, on the original date, keeping the original rows. Every
/// account then nets to what it was before the document was posted.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class DeleteTests(ApiFactory factory) : IAsyncLifetime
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

    /// <summary>Net balance (Dr - Cr) of every account in the ledger, as comparable text.</summary>
    private async Task<string> LedgerBalancesAsync()
    {
        var rows = await Db.RowsAsync("""
            SELECT RefType, RefID, Net = SUM(CASE WHEN DrCrType = 'Dr' THEN Amount ELSE -Amount END)
            FROM AccountTransactions GROUP BY RefType, RefID
            HAVING SUM(CASE WHEN DrCrType = 'Dr' THEN Amount ELSE -Amount END) <> 0
            ORDER BY RefType, RefID
            """);
        return string.Join("; ", rows.Select(r => $"{r["RefType"]}:{r["RefID"]}={r["Net"]:0.00}"));
    }

    private Task<int> VoucherRowsAsync(string sourceType, int id, bool reversal) => Db.ScalarAsync<int>($"""
        SELECT COUNT(*) FROM AccountTransactions t
        JOIN DocumentVouchers d ON t.VoucherNo = d.{(reversal ? "ReversalVoucherNo" : "VoucherNo")}
        WHERE d.SourceType = @sourceType AND d.SourceID = @id
        """, new { sourceType, id });

    [Fact]
    public async Task Deleting_a_paid_sale_reverses_its_vouchers_and_puts_stock_back()
    {
        var a = await _s.ProductAsync("A");
        var batch = await _s.PurchaseAsync((a, 5, 100));
        var before = await LedgerBalancesAsync();
        var sale = await _s.SellAsync([(a, 2, 150)], [(a, batch, 2)]);
        var paid = await _s.TrySellAsync([(a, 1, 150)], [(a, batch, 1)], paid: 100);
        Assert.True(paid.IsSuccess, paid.ToString());
        var paidSale = paid.Body.GetProperty("saleID").GetInt32();

        Assert.Equal(HttpStatusCode.NoContent, (await _api.DeleteAsync($"/api/Sales/sales/{sale}")).Status);
        Assert.Equal(HttpStatusCode.NoContent, (await _api.DeleteAsync($"/api/Sales/sales/{paidSale}")).Status);

        Assert.Equal(before, await LedgerBalancesAsync());
        Assert.Equal(5m, await Db.StockAsync(a));
        await _s.AssertStockMatchesBatchesAsync(a);
        // The originals stay; each voucher has an equal-sized reversal (sale + receive = 2 vouchers).
        Assert.Equal(4, await VoucherRowsAsync("Sale", paidSale, reversal: false));
        Assert.Equal(4, await VoucherRowsAsync("Sale", paidSale, reversal: true));
        Assert.Equal(0, await Db.ScalarAsync<int>("SELECT COUNT(*) FROM Sales WHERE SaleID IN (@sale, @paidSale)", new { sale, paidSale }));
    }

    [Fact]
    public async Task A_reversal_is_dated_on_the_original_voucher_date()
    {
        var a = await _s.ProductAsync("A");
        var batch = await _s.PurchaseAsync((a, 5, 100));
        var sale = await _s.SellAsync([(a, 1, 150)], [(a, batch, 1)]);
        // Pretend the sale was posted last month: its reversal must land in that month too.
        await Db.ScalarAsync<int>("""
            UPDATE t SET TransDate = '2026-10-15' FROM AccountTransactions t
            JOIN DocumentVouchers d ON d.VoucherNo = t.VoucherNo WHERE d.SourceType = 'Sale' AND d.SourceID = @sale;
            SELECT 1;
            """, new { sale });

        Assert.Equal(HttpStatusCode.NoContent, (await _api.DeleteAsync($"/api/Sales/sales/{sale}")).Status);

        var dates = await Db.RowsAsync("""
            SELECT DISTINCT t.TransDate, t.VoucherNo FROM AccountTransactions t
            JOIN DocumentVouchers d ON t.VoucherNo = d.ReversalVoucherNo WHERE d.SourceType = 'Sale' AND d.SourceID = @sale
            """, new { sale });
        Assert.NotEmpty(dates);
        Assert.All(dates, r => Assert.Equal(new DateTime(2026, 10, 15), (DateTime)r["TransDate"]!));
        Assert.All(dates, r => Assert.StartsWith("RV-26-10-15-", (string)r["VoucherNo"]!));
    }

    [Fact]
    public async Task Deleting_a_paid_purchase_reverses_the_purchase_and_its_payment()
    {
        var a = await _s.ProductAsync("A");
        var before = await LedgerBalancesAsync();
        var res = await _s.TryPaidPurchaseAsync(40, Scenario.CashLedger, (a, 10, 10));
        Assert.True(res.IsSuccess, res.ToString());
        var purchase = res.Body.GetInt32();

        Assert.Equal(HttpStatusCode.NoContent, (await _api.DeleteAsync($"/api/Purchase/purchase/{purchase}")).Status);

        Assert.Equal(before, await LedgerBalancesAsync());
        Assert.Equal(0m, await Db.StockAsync(a));
        Assert.Equal(4, await VoucherRowsAsync("Purchase", purchase, reversal: true));
    }

    [Fact]
    public async Task Deleting_a_purchase_return_restores_stock_batch_and_ledger()
    {
        var a = await _s.ProductAsync("A");
        var purchase = await _s.PurchaseAsync((a, 5, 100));
        var line = await _s.PurchaseLineAsync(purchase, a);
        var before = await LedgerBalancesAsync();
        var ret = await _s.TryPurchaseReturnAsync(purchase, a, line, 2);
        Assert.True(ret.IsSuccess, ret.ToString());
        var returnId = await Db.ScalarAsync<int>("SELECT MAX(PurchaseReturnID) FROM PurchaseReturns WHERE PurchaseID = @purchase", new { purchase });

        Assert.Equal(HttpStatusCode.NoContent, (await _api.DeleteAsync($"/api/Purchase/purchasereturn/{returnId}")).Status);

        Assert.Equal(before, await LedgerBalancesAsync());
        Assert.Equal(5m, await Db.StockAsync(a));
        Assert.Equal(5m, await Db.BatchAsync(a, purchase));
        await _s.AssertStockMatchesBatchesAsync(a);
    }

    [Fact]
    public async Task A_purchase_whose_stock_was_sold_cannot_be_deleted()
    {
        var a = await _s.ProductAsync("A");
        var purchase = await _s.PurchaseAsync((a, 5, 100));
        await _s.SellAsync([(a, 1, 150)], [(a, purchase, 1)]);
        var before = await LedgerBalancesAsync();

        var res = await _api.DeleteAsync($"/api/Purchase/purchase/{purchase}");

        Assert.Equal(HttpStatusCode.BadRequest, res.Status);
        Assert.Contains("sold", res.Error);
        Assert.Equal(before, await LedgerBalancesAsync());
        Assert.Equal(4m, await Db.StockAsync(a));
    }

    [Fact]
    public async Task A_sale_with_a_customer_return_cannot_be_deleted()
    {
        var a = await _s.ProductAsync("A");
        var batch = await _s.PurchaseAsync((a, 5, 100));
        var sale = await _s.SellAsync([(a, 2, 150)], [(a, batch, 2)]);
        var ret = await _s.TrySalesReturnAsync(sale, a, await _s.SaleLineAsync(sale, a), batch, 1);
        Assert.True(ret.IsSuccess, ret.ToString());

        var res = await _api.DeleteAsync($"/api/Sales/sales/{sale}");

        Assert.Equal(HttpStatusCode.BadRequest, res.Status);
        Assert.Contains("return", res.Error);
        Assert.Equal(4m, await Db.StockAsync(a));
    }

    /// <summary>Its vouchers can't be identified (e.g. posted before the link existed and not matched).</summary>
    [Fact]
    public async Task A_document_with_no_linked_voucher_is_refused_and_left_intact()
    {
        var a = await _s.ProductAsync("A");
        var batch = await _s.PurchaseAsync((a, 5, 100));
        var sale = await _s.SellAsync([(a, 1, 150)], [(a, batch, 1)]);
        await Db.ScalarAsync<int>("DELETE FROM DocumentVouchers WHERE SourceType = 'Sale' AND SourceID = @sale; SELECT 1;", new { sale });

        var res = await _api.DeleteAsync($"/api/Sales/sales/{sale}");

        Assert.Equal(HttpStatusCode.BadRequest, res.Status);
        Assert.Contains("cannot be identified", res.Error);
        Assert.Equal(1, await Db.ScalarAsync<int>("SELECT COUNT(*) FROM Sales WHERE SaleID = @sale", new { sale }));
        Assert.Equal(4m, await Db.StockAsync(a));
    }

    /// <summary>Vouchers posted before this change are linked by the backfill the migration runs.</summary>
    [Fact]
    public async Task The_backfill_links_existing_vouchers_by_their_exact_description()
    {
        var a = await _s.ProductAsync("A");
        var batch = await _s.PurchaseAsync((a, 5, 100));
        var paid = await _s.TrySellAsync([(a, 1, 150)], [(a, batch, 1)], paid: 100);
        var sale = paid.Body.GetProperty("saleID").GetInt32();
        var invoiceNo = await Db.ScalarAsync<string>("SELECT InvoiceNo FROM Sales WHERE SaleID = @sale", new { sale });
        // A manual voucher that merely mentions the invoice must not be swept in.
        await Db.ScalarAsync<int>("""
            INSERT INTO AccountTransactions (TransDate, VoucherNo, TransType, RefType, RefID, PaymentMethod, Amount, DrCrType, Description, UserID)
            VALUES (CAST(dbo.fn_BusinessNow() AS DATE), 'MANUAL-TEST-1', 'Receive', 'Customer', @c, 'Cash', 5, 'Cr', N'Extra payment for ' + @no, 'test');
            DELETE FROM DocumentVouchers WHERE SourceType = 'Sale' AND SourceID = @sale;
            SELECT 1;
            """, new { c = _s.CustomerId, no = invoiceNo, sale });

        var assembly = typeof(InventoryAPI.Infrastructure.Persistence.InventoryDbContext).Assembly;
        var resource = assembly.GetManifestResourceNames().Single(n => n.EndsWith("BackfillDocumentVouchers.sql"));
        using var reader = new StreamReader(assembly.GetManifestResourceStream(resource)!);
        await Db.ScalarAsync<object>(await reader.ReadToEndAsync());

        Assert.Equal(2, await Db.ScalarAsync<int>("SELECT COUNT(*) FROM DocumentVouchers WHERE SourceType = 'Sale' AND SourceID = @sale", new { sale }));
        Assert.Equal(0, await Db.ScalarAsync<int>("SELECT COUNT(*) FROM DocumentVouchers WHERE VoucherNo = 'MANUAL-TEST-1'"));
        await Db.ScalarAsync<int>("DELETE FROM AccountTransactions WHERE VoucherNo = 'MANUAL-TEST-1'; SELECT 1;");
    }

    [Fact]
    public async Task Only_admins_can_delete()
    {
        var a = await _s.ProductAsync("A");
        var batch = await _s.PurchaseAsync((a, 5, 100));
        var sale = await _s.SellAsync([(a, 1, 150)], [(a, batch, 1)]);

        var name = "u" + Guid.NewGuid().ToString("N")[..10];
        var registered = await new ApiClient(factory.CreateClient()).PostAsync("/api/Auth/register", new
        {
            username = name, email = $"{name}@example.test", password = "Test@12345", fullName = "Plain User", role = "User",
        });
        var asUser = new ApiClient(factory.CreateClient(), registered.Body.GetProperty("token").GetString());

        Assert.Equal(HttpStatusCode.Forbidden, (await asUser.DeleteAsync($"/api/Sales/sales/{sale}")).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await new ApiClient(factory.CreateClient()).DeleteAsync($"/api/Sales/sales/{sale}")).Status);
        Assert.Equal(1, await Db.ScalarAsync<int>("SELECT COUNT(*) FROM Sales WHERE SaleID = @sale", new { sale }));
        Assert.Equal(HttpStatusCode.NotFound, (await _api.DeleteAsync("/api/Sales/sales/999999")).Status);
    }
}
