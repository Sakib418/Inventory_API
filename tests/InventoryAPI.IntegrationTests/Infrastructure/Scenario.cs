using System.Net;

namespace InventoryAPI.IntegrationTests.Infrastructure;

/// <summary>
/// A fresh supplier, customer and set of products per test, so tests sharing one database never
/// see each other's stock. Wraps the posting endpoints with the payload shapes the frontend sends.
/// </summary>
public sealed class Scenario
{
    /// <summary>"Cash-1" in the seeded chart of accounts.</summary>
    public const int CashLedger = 7;

    private readonly ApiClient _api;
    private readonly Db _db;
    private readonly string _tag = Guid.NewGuid().ToString("N")[..8];
    private int _categoryId, _brandId;

    private Scenario(ApiClient api, Db db)
    {
        _api = api;
        _db = db;
    }

    /// <summary>Unique to this scenario; part of every name, description and barcode it creates.</summary>
    public string Tag => _tag;

    public int SupplierId { get; private set; }
    public int CustomerId { get; private set; }
    public string UserId { get; private set; } = string.Empty;

    public static async Task<Scenario> CreateAsync(ApiClient api, Db db)
    {
        var s = new Scenario(api, db);
        s.UserId = await db.ScalarAsync<string>("SELECT CAST(Id AS nvarchar(50)) FROM AspNetUsers WHERE Email = @e", new { e = ApiClient.SuperAdminEmail });

        await s.Expect(api.PostAsync("/api/Product/categories", new { categoryName = $"Cat-{s._tag}", createdBy = s.UserId }));
        await s.Expect(api.PostAsync("/api/Product/brands", new { brandName = $"Brand-{s._tag}", createdBy = s.UserId }));
        await s.Expect(api.PostAsync("/api/Product/Customer", new { customerName = $"Cust-{s._tag}", creditLimit = 100000, createdBy = s.UserId }));
        await s.Expect(api.PostAsync("/api/Product/Supplier", new { supplierName = $"Supp-{s._tag}", createdBy = s.UserId }));

        s._categoryId = await db.ScalarAsync<int>("SELECT CategoryID FROM Categories WHERE CategoryName = @n", new { n = $"Cat-{s._tag}" });
        s._brandId = await db.ScalarAsync<int>("SELECT BrandID FROM Brands WHERE BrandName = @n", new { n = $"Brand-{s._tag}" });
        s.CustomerId = await db.ScalarAsync<int>("SELECT CustomerID FROM Customers WHERE CustomerName = @n", new { n = $"Cust-{s._tag}" });
        s.SupplierId = await db.ScalarAsync<int>("SELECT SupplierID FROM Suppliers WHERE SupplierName = @n", new { n = $"Supp-{s._tag}" });
        return s;
    }

    public async Task<int> ProductAsync(string name)
    {
        var barcode = $"{name}-{_tag}";
        await Expect(_api.PostAsync("/api/Product/products", new
        {
            productDescription = $"{name} {_tag}",
            categoryID = _categoryId,
            brandID = _brandId,
            measureUnit = "pcs",
            salePrice = 150,
            barcode,
            isActive = true,
        }));
        return await _db.ScalarAsync<int>("SELECT ProductID FROM Products WHERE Barcode = @barcode", new { barcode });
    }

    public Task<ApiResponse> TryPurchaseAsync(params (int Product, decimal Qty, decimal Price)[] lines)
        => TryPaidPurchaseAsync(0, null, lines);

    /// <summary>A purchase paid (partly) on the spot from <paramref name="ledger"/>.</summary>
    public Task<ApiResponse> TryPaidPurchaseAsync(decimal paid, int? ledger, params (int Product, decimal Qty, decimal Price)[] lines)
        => _api.PostAsync("/api/Purchase/purchase", new
        {
            supplierID = SupplierId,
            purchaseDate = "2026-12-01T10:00:00",
            supplierInvoiceNo = _tag,
            subtotal = lines.Sum(l => l.Qty * l.Price),
            discount = 0,
            vat = 0,
            paidAmount = paid,
            paymentLedgerID = ledger,
            userID = 1,
            note = "integration test",
            purchaseDetails = lines.Select(l => new { productID = l.Product, quantity = l.Qty, unitPrice = l.Price }),
        });

    /// <summary>Posts a purchase and returns its PurchaseID (= the batch id).</summary>
    public async Task<int> PurchaseAsync(params (int Product, decimal Qty, decimal Price)[] lines)
        => (await Expect(TryPurchaseAsync(lines))).Body.GetInt32();

    public Task<ApiResponse> TrySellAsync(
        (int Product, decimal Qty, decimal Price)[] lines,
        (int Product, int Batch, decimal Qty)[] allocations,
        decimal paid = 0,
        int ledger = CashLedger)
        => _api.PostAsync("/api/Sales/sales", new
        {
            customerID = CustomerId,
            subtotal = lines.Sum(l => l.Qty * l.Price),
            discount = 0,
            vat = 0,
            paidAmount = paid,
            userID = 1,
            paymentLedgerID = ledger,
            saleDetails = lines.Select(l => new { productID = l.Product, quantity = l.Qty, unitPrice = l.Price, itemDiscount = 0 }),
            salesWiseGRNDetails = allocations.Select(a => new { productID = a.Product, purchaseID = a.Batch, salesQty = a.Qty }),
        });

    /// <summary>Posts a sale and returns its SaleID.</summary>
    public async Task<int> SellAsync((int Product, decimal Qty, decimal Price)[] lines, (int Product, int Batch, decimal Qty)[] allocations)
        => (await Expect(TrySellAsync(lines, allocations))).Body.GetProperty("saleID").GetInt32();

    public Task<int> SaleLineAsync(int saleId, int productId)
        => _db.ScalarAsync<int>("SELECT SaleDetailID FROM SaleDetails WHERE SaleID = @saleId AND ProductID = @productId", new { saleId, productId });

    public Task<int> PurchaseLineAsync(int purchaseId, int productId)
        => _db.ScalarAsync<int>("SELECT PurchaseDetailID FROM PurchaseDetails WHERE PurchaseID = @purchaseId AND ProductID = @productId", new { purchaseId, productId });

    public Task<ApiResponse> TrySalesReturnAsync(int saleId, int productId, int saleLine, int? batch, decimal qty, decimal price = 150)
        => _api.PostAsync("/api/Sales/salesReturn", new
        {
            saleID = saleId,
            returnDate = "2026-12-01T15:00:00",
            reason = "integration test",
            userID = UserId,
            totalReturnAmount = qty * price,
            customerID = CustomerId,
            salesReturnDetails = new[] { new { productID = productId, quantity = qty, unitPrice = price, grnid = batch, salesDetailID = saleLine } },
        });

    public Task<ApiResponse> TryPurchaseReturnAsync(int purchaseId, int productId, int purchaseLine, decimal qty, decimal price = 100)
        => _api.PostAsync("/api/Purchase/purchasereturn", new
        {
            purchaseID = purchaseId,
            reason = "integration test",
            userID = UserId,
            totalReturnAmount = qty * price,
            supplierID = SupplierId,
            purchaseReturnDetails = new[] { new { productID = productId, quantity = qty, unitPrice = price, purchaseDetailID = purchaseLine } },
        });

    /// <summary>Stock on hand equals the sum of what is left in the product's batches.</summary>
    public async Task AssertStockMatchesBatchesAsync(int productId)
    {
        var onHand = await _db.StockAsync(productId);
        var inBatches = await _db.ScalarAsync<decimal>(
            "SELECT ISNULL(SUM(AvailableQty), 0) FROM dbo.fn_GetBatchAvailability(@productId)", new { productId });
        Assert.True(onHand == inBatches, $"product {productId}: SIH {onHand} but batches hold {inBatches}");
        Assert.True(onHand >= 0, $"product {productId}: negative stock {onHand}");
    }

    private async Task<ApiResponse> Expect(Task<ApiResponse> call)
    {
        var res = await call;
        Assert.True(res.IsSuccess, $"setup call failed: {res}");
        return res;
    }
}
