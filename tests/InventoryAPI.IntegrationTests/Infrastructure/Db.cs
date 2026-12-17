using Microsoft.Data.SqlClient;

namespace InventoryAPI.IntegrationTests.Infrastructure;

/// <summary>Direct SQL access for asserting on what the API actually wrote.</summary>
public sealed class Db(string connectionString)
{
    public async Task<T> ScalarAsync<T>(string sql, object? args = null)
    {
        await using var conn = new SqlConnection(connectionString);
        await conn.OpenAsync();
        await using var cmd = Command(conn, sql, args);
        var value = await cmd.ExecuteScalarAsync();
        if (value is null or DBNull)
            return default!;
        var target = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
        return (T)Convert.ChangeType(value, target);
    }

    public async Task<List<Dictionary<string, object?>>> RowsAsync(string sql, object? args = null)
    {
        await using var conn = new SqlConnection(connectionString);
        await conn.OpenAsync();
        await using var cmd = Command(conn, sql, args);
        await using var reader = await cmd.ExecuteReaderAsync();
        var rows = new List<Dictionary<string, object?>>();
        while (await reader.ReadAsync())
        {
            var row = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < reader.FieldCount; i++)
                row[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
            rows.Add(row);
        }
        return rows;
    }

    /// <summary>Stock on hand (<c>Products.SIH</c>).</summary>
    public Task<decimal> StockAsync(int productId)
        => ScalarAsync<decimal>("SELECT ISNULL(SIH, 0) FROM Products WHERE ProductID = @productId", new { productId });

    /// <summary>What is left in one purchase batch, from the same function the guards use.</summary>
    public Task<decimal?> BatchAsync(int productId, int purchaseId)
        => ScalarAsync<decimal?>(
            "SELECT AvailableQty FROM dbo.fn_GetBatchAvailability(@productId) WHERE PurchaseID = @purchaseId",
            new { productId, purchaseId });

    /// <summary>
    /// Row counts plus every product's stock: a rejected posting must leave all of it unchanged.
    /// </summary>
    public async Task<string> SnapshotAsync()
    {
        string[] tables =
        [
            "Sales", "SaleDetails", "SalesWiseGRNDetails", "SalesReturns", "SalesReturnDetails",
            "Purchases", "PurchaseDetails", "PurchaseReturns", "PurchaseReturnDetails", "AccountTransactions",
        ];
        var parts = new List<string>();
        foreach (var t in tables)
            parts.Add($"{t}={await ScalarAsync<int>($"SELECT COUNT(*) FROM {t}")}");
        foreach (var row in await RowsAsync("SELECT ProductID, ISNULL(SIH, 0) AS SIH FROM Products ORDER BY ProductID"))
            parts.Add($"SIH[{row["ProductID"]}]={row["SIH"]}");
        foreach (var row in await RowsAsync("SELECT PurchaseDetailID, BalanceQty FROM PurchaseDetails ORDER BY PurchaseDetailID"))
            parts.Add($"Bal[{row["PurchaseDetailID"]}]={row["BalanceQty"]}");
        return string.Join(", ", parts);
    }

    private static SqlCommand Command(SqlConnection conn, string sql, object? args)
    {
        var cmd = new SqlCommand(sql, conn);
        if (args is not null)
            foreach (var p in args.GetType().GetProperties())
                cmd.Parameters.AddWithValue("@" + p.Name, p.GetValue(args) ?? DBNull.Value);
        return cmd;
    }
}
