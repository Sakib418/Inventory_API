using System.Net;
using System.Text.Json;
using InventoryAPI.IntegrationTests.Infrastructure;

namespace InventoryAPI.IntegrationTests;

/// <summary>
/// The list screens page on the server: <c>GET …/paged?page=&amp;pageSize=&amp;search=</c> returns
/// <c>{ items, page, pageSize, totalCount, hasMore }</c>, with items shaped exactly like the
/// full-list endpoint's. Tests share one database, so every assertion is narrowed to this
/// scenario's records by searching for its tag.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class PagedListTests(ApiFactory factory) : IAsyncLifetime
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

    private async Task<JsonElement> PageAsync(string path)
    {
        var res = await _api.GetAsync(path);
        Assert.True(res.Status == HttpStatusCode.OK, res.ToString());
        return res.Body;
    }

    private static List<int> Ids(JsonElement page, string idField)
        => page.GetProperty("items").EnumerateArray().Select(i => i.GetProperty(idField).GetInt32()).ToList();

    private static string Q(string s) => Uri.EscapeDataString(s);

    [Fact]
    public async Task Pages_are_disjoint_and_counted_and_the_last_page_has_no_more()
    {
        var a = await _s.ProductAsync("A");
        var b = await _s.ProductAsync("B");
        var c = await _s.ProductAsync("C");

        var p1 = await PageAsync($"/api/Product/products/paged?page=1&pageSize=2&search={_s.Tag}");
        var p2 = await PageAsync($"/api/Product/products/paged?page=2&pageSize=2&search={_s.Tag}");
        var p3 = await PageAsync($"/api/Product/products/paged?page=3&pageSize=2&search={_s.Tag}");

        Assert.Equal(1, p1.GetProperty("page").GetInt32());
        Assert.Equal(2, p1.GetProperty("pageSize").GetInt32());
        Assert.Equal(3, p1.GetProperty("totalCount").GetInt32());
        Assert.True(p1.GetProperty("hasMore").GetBoolean());

        Assert.Equal(2, p2.GetProperty("page").GetInt32());
        Assert.Equal(3, p2.GetProperty("totalCount").GetInt32());
        Assert.False(p2.GetProperty("hasMore").GetBoolean());

        // Same order as the full list (ID ascending), no overlap, nothing missing.
        Assert.Equal([a, b], Ids(p1, "productID"));
        Assert.Equal([c], Ids(p2, "productID"));

        Assert.Empty(Ids(p3, "productID"));
        Assert.False(p3.GetProperty("hasMore").GetBoolean());
    }

    [Theory]
    [InlineData("pageSize=1000", 1, 100)]
    [InlineData("pageSize=0", 1, 1)]
    [InlineData("pageSize=-5", 1, 1)]
    [InlineData("page=0", 1, 25)]
    [InlineData("page=-3&pageSize=10", 1, 10)]
    [InlineData("", 1, 25)]
    public async Task Page_and_page_size_are_clamped(string query, int page, int pageSize)
    {
        var body = await PageAsync($"/api/Product/brands/paged?{query}");
        Assert.Equal(page, body.GetProperty("page").GetInt32());
        Assert.Equal(pageSize, body.GetProperty("pageSize").GetInt32());
        Assert.True(body.GetProperty("items").GetArrayLength() <= pageSize);
    }

    [Fact]
    public async Task A_blank_search_is_no_filter()
    {
        var all = await PageAsync("/api/Product/categories/paged");
        var blank = await PageAsync("/api/Product/categories/paged?search=%20%20");
        Assert.Equal(all.GetProperty("totalCount").GetInt32(), blank.GetProperty("totalCount").GetInt32());
        Assert.Equal(await Db.ScalarAsync<int>("SELECT COUNT(*) FROM Categories"), all.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Products_are_found_by_brand_name_or_category_name_ignoring_case_and_padding()
    {
        var a = await _s.ProductAsync("A");
        var b = await _s.ProductAsync("B");

        // Neither the description ("A <tag>") nor the barcode ("A-<tag>") contains "Brand-" / "Cat-".
        var byBrand = await PageAsync($"/api/Product/products/paged?search={Q($"  BRAND-{_s.Tag.ToUpperInvariant()} ")}");
        Assert.Equal([a, b], Ids(byBrand, "productID"));
        Assert.Equal(2, byBrand.GetProperty("totalCount").GetInt32());

        var byCategory = await PageAsync($"/api/Product/products/paged?search={Q($"cat-{_s.Tag}")}");
        Assert.Equal([a, b], Ids(byCategory, "productID"));

        var byBarcode = await PageAsync($"/api/Product/products/paged?search={Q($"B-{_s.Tag}")}");
        Assert.Equal([b], Ids(byBarcode, "productID"));

        var none = await PageAsync($"/api/Product/products/paged?search={Q($"no-such-{_s.Tag}")}");
        Assert.Equal(0, none.GetProperty("totalCount").GetInt32());
        Assert.False(none.GetProperty("hasMore").GetBoolean());
    }

    [Fact]
    public async Task Customers_and_suppliers_are_found_by_phone_and_email()
    {
        var phone = "01" + Random.Shared.NextInt64(100_000_000, 999_999_999);
        var email = $"p{_s.Tag}@example.com";
        var name = $"Paged-{_s.Tag}";

        Assert.True((await _api.PostAsync("/api/Product/Customer", new { customerName = name, phone, email, createdBy = _s.UserId })).IsSuccess);
        Assert.True((await _api.PostAsync("/api/Product/Supplier", new { supplierName = name, phone, email, createdBy = _s.UserId })).IsSuccess);
        var customerId = await Db.ScalarAsync<int>("SELECT CustomerID FROM Customers WHERE CustomerName = @name", new { name });
        var supplierId = await Db.ScalarAsync<int>("SELECT SupplierID FROM Suppliers WHERE SupplierName = @name", new { name });

        Assert.Equal([customerId], Ids(await PageAsync($"/api/Product/Customer/paged?search={phone}"), "customerID"));
        Assert.Equal([supplierId], Ids(await PageAsync($"/api/Product/suppliers/paged?search={phone}"), "supplierID"));
        Assert.Equal([customerId], Ids(await PageAsync($"/api/Product/Customer/paged?search={Q(email.ToUpperInvariant())}"), "customerID"));
        Assert.Equal([supplierId], Ids(await PageAsync($"/api/Product/suppliers/paged?search={Q(email)}"), "supplierID"));

        // By name: the scenario's own party ("Cust-<tag>") and this one ("Paged-<tag>").
        Assert.Equal([_s.CustomerId, customerId], Ids(await PageAsync($"/api/Product/Customer/paged?search={_s.Tag}"), "customerID"));
        Assert.Equal([_s.SupplierId, supplierId], Ids(await PageAsync($"/api/Product/suppliers/paged?search={_s.Tag}"), "supplierID"));
    }

    [Fact]
    public async Task Brands_and_categories_are_found_by_name()
    {
        var brandId = await Db.ScalarAsync<int>("SELECT BrandID FROM Brands WHERE BrandName = @n", new { n = $"Brand-{_s.Tag}" });
        var categoryId = await Db.ScalarAsync<int>("SELECT CategoryID FROM Categories WHERE CategoryName = @n", new { n = $"Cat-{_s.Tag}" });

        Assert.Equal([brandId], Ids(await PageAsync($"/api/Product/brands/paged?search={_s.Tag}"), "brandID"));
        Assert.Equal([categoryId], Ids(await PageAsync($"/api/Product/categories/paged?search={_s.Tag}"), "categoryID"));
    }

    [Theory]
    [InlineData("/api/Product/products", "productID")]
    [InlineData("/api/Product/Customer", "customerID")]
    [InlineData("/api/Product/suppliers", "supplierID")]
    [InlineData("/api/Product/brands", "brandID")]
    [InlineData("/api/Product/categories", "categoryID")]
    public async Task Paged_items_have_the_full_lists_shape(string list, string idField)
    {
        await _s.ProductAsync("A");

        var item = (await PageAsync($"{list}/paged?search={_s.Tag}")).GetProperty("items")[0];
        var id = item.GetProperty(idField).GetInt32();
        var full = (await PageAsync(list)).EnumerateArray().Single(r => r.GetProperty(idField).GetInt32() == id);

        Assert.Equal(
            full.EnumerateObject().Select(p => p.Name).ToList(),
            item.EnumerateObject().Select(p => p.Name).ToList());
        // Same record, same values (outstandingBalance included).
        Assert.Equal(full.GetRawText(), item.GetRawText());
    }

    [Fact]
    public async Task Outstanding_balances_on_the_paged_lists_match_the_full_lists()
    {
        var a = await _s.ProductAsync("A");
        var batch = (await _s.TryPaidPurchaseAsync(40, Scenario.CashLedger, (a, 10, 10))).Body.GetInt32();
        var sold = await _s.TrySellAsync([(a, 2, 25)], [(a, batch, 2)], paid: 20);
        Assert.True(sold.IsSuccess, sold.ToString());

        static decimal Balance(JsonElement rows, string idField, int id)
            => rows.EnumerateArray().Single(r => r.GetProperty(idField).GetInt32() == id).GetProperty("outstandingBalance").GetDecimal();

        var customerPaged = Balance((await PageAsync($"/api/Product/Customer/paged?search={_s.Tag}")).GetProperty("items"), "customerID", _s.CustomerId);
        Assert.Equal(30m, customerPaged);
        Assert.Equal(Balance(await PageAsync("/api/Product/Customer"), "customerID", _s.CustomerId), customerPaged);

        var supplierPaged = Balance((await PageAsync($"/api/Product/suppliers/paged?search={_s.Tag}")).GetProperty("items"), "supplierID", _s.SupplierId);
        Assert.Equal(60m, supplierPaged);
        Assert.Equal(Balance(await PageAsync("/api/Product/suppliers"), "supplierID", _s.SupplierId), supplierPaged);
    }

    [Fact]
    public async Task Products_paged_is_not_taken_for_a_product_id()
    {
        var body = await PageAsync("/api/Product/products/paged");
        Assert.Equal(JsonValueKind.Object, body.ValueKind);
        Assert.True(body.TryGetProperty("items", out _), body.GetRawText());
        Assert.True(body.TryGetProperty("totalCount", out _), body.GetRawText());

        // products/{id} still works alongside it.
        var a = await _s.ProductAsync("A");
        Assert.Equal(a, (await PageAsync($"/api/Product/products/{a}")).GetProperty("productID").GetInt32());
    }

    [Theory]
    [InlineData("/api/Product/products/paged")]
    [InlineData("/api/Product/Customer/paged")]
    [InlineData("/api/Product/suppliers/paged")]
    [InlineData("/api/Product/brands/paged")]
    [InlineData("/api/Product/categories/paged")]
    public async Task Paged_lists_require_a_token(string path)
    {
        var anonymous = new ApiClient(factory.CreateClient());
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(path)).Status);
    }

    [Fact]
    public async Task The_sales_list_reads_sales_posted_without_a_user_id()
    {
        var a = await _s.ProductAsync("A");
        var batch = await _s.PurchaseAsync((a, 5, 10));
        var sale = await _s.SellAsync([(a, 1, 25)], [(a, batch, 1)]);
        // Sales take the user from the JWT; the int column stays NULL, which used to 500 the list.
        Assert.Null(await Db.ScalarAsync<int?>("SELECT UserID FROM Sales WHERE SaleID = @sale", new { sale }));

        var list = await PageAsync("/api/Sales/sales");
        var row = list.EnumerateArray().First(r => r.GetProperty("saleID").GetInt32() == sale);
        Assert.Equal(JsonValueKind.Null, row.GetProperty("userID").ValueKind);

        Assert.Equal(sale, (await PageAsync($"/api/Sales/sales/{sale}")).GetProperty("saleID").GetInt32());
    }
}
