using Microsoft.Data.SqlClient;
using InventoryAPI.IntegrationTests.Infrastructure;

namespace InventoryAPI.IntegrationTests;

/// <summary>Constraints added by the DatabaseIntegrity migration, on a database built from scratch.</summary>
[Collection(ApiCollection.Name)]
public sealed class IntegrityTests(ApiFactory factory) : IAsyncLifetime
{
    private static readonly string[] ForeignKeys =
    [
        "FK_SaleDetails_Products_ProductID",
        "FK_SalesWiseGRNDetails_Products_ProductID",
        "FK_SalesWiseGRNDetails_Purchases_PurchaseID",
        "FK_SalesReturnDetails_Products_ProductID",
        "FK_SalesReturnDetails_SaleDetails_SalesDetailID",
        "FK_SalesReturnDetails_Purchases_GRNID",
        "FK_SalesReturnDetails_Purchases_PurchaseID",
        "FK_PurchaseReturnDetails_Products_ProductID",
        "FK_PurchaseReturnDetails_PurchaseDetails_PurchaseDetailID",
        "FK_PurchaseReturnDetails_Purchases_PurchaseID",
    ];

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
    public async Task Every_new_foreign_key_exists_and_is_trusted()
    {
        foreach (var fk in ForeignKeys)
            Assert.Equal(0, await Db.ScalarAsync<int?>("SELECT CAST(is_not_trusted AS int) FROM sys.foreign_keys WHERE name = @fk", new { fk }) ?? -1);
    }

    [Fact]
    public async Task A_sale_line_for_a_product_that_does_not_exist_is_refused_by_the_database()
    {
        var a = await _s.ProductAsync("A");
        var batch = await _s.PurchaseAsync((a, 2, 10));
        var sale = await _s.SellAsync([(a, 1, 20)], [(a, batch, 1)]);

        await Assert.ThrowsAsync<SqlException>(() => Db.ScalarAsync<int>(
            "INSERT INTO SaleDetails (SaleID, ProductID, Quantity, UnitPrice, ItemDiscount) VALUES (@sale, 999999, 1, 1, 0); SELECT 0", new { sale }));
    }

    [Fact]
    public async Task Stock_and_batch_balances_cannot_go_negative_or_be_null()
    {
        var a = await _s.ProductAsync("A");
        var batch = await _s.PurchaseAsync((a, 2, 10));

        await Assert.ThrowsAsync<SqlException>(() => Db.ScalarAsync<int>("UPDATE Products SET SIH = -1 WHERE ProductID = @a; SELECT 0", new { a }));
        await Assert.ThrowsAsync<SqlException>(() => Db.ScalarAsync<int>("UPDATE PurchaseDetails SET BalanceQty = -1 WHERE PurchaseID = @batch; SELECT 0", new { batch }));
        await Assert.ThrowsAsync<SqlException>(() => Db.ScalarAsync<int>("UPDATE Products SET SIH = NULL WHERE ProductID = @a; SELECT 0", new { a }));
    }

    [Fact]
    public async Task The_ledger_has_indexes_for_party_and_voucher_lookups()
    {
        foreach (var index in new[] { "IX_AccountTransactions_RefType_RefID_TransDate", "IX_AccountTransactions_VoucherNo" })
            Assert.Equal(1, await Db.ScalarAsync<int>("SELECT COUNT(*) FROM sys.indexes WHERE name = @index", new { index }));
    }

    /// <summary>
    /// Sales recorded before batch allocation have no allocation rows; their returns carry no batch.
    /// sp_AddSalesReturnDetail stores GRNID = NULL for them, which the NOT NULL column used to refuse
    /// with a 500.
    /// </summary>
    [Fact]
    public async Task A_return_against_a_sale_from_before_batch_allocation_succeeds()
    {
        var a = await _s.ProductAsync("A");
        var batch = await _s.PurchaseAsync((a, 5, 10));
        var sale = await _s.SellAsync([(a, 2, 20)], [(a, batch, 2)]);
        await Db.ScalarAsync<int>("DELETE FROM SalesWiseGRNDetails WHERE SalesInvoiceID = @sale; SELECT 0", new { sale }); // as an older sale
        var stockBefore = await Db.StockAsync(a);

        var res = await _s.TrySalesReturnAsync(sale, a, await _s.SaleLineAsync(sale, a), batch: null, qty: 1, price: 20);

        Assert.True(res.IsSuccess, res.ToString());
        Assert.Equal(stockBefore + 1, await Db.StockAsync(a));
        Assert.Null(await Db.ScalarAsync<int?>(
            "SELECT TOP 1 d.GRNID FROM SalesReturnDetails d JOIN SalesReturns r ON r.SalesReturnID = d.SalesReturnID WHERE r.SaleID = @sale", new { sale }));
    }
}
