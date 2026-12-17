using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace InventoryAPI.IntegrationTests.Infrastructure;

/// <summary>A response with its status and parsed JSON body (if any).</summary>
public sealed record ApiResponse(HttpStatusCode Status, JsonElement Body, string Raw)
{
    /// <summary>The <c>error</c> text of a 400 from a business-rule rejection.</summary>
    public string Error => Body.ValueKind == JsonValueKind.Object && Body.TryGetProperty("error", out var e) ? e.GetString() ?? "" : Raw;

    public bool IsSuccess => (int)Status is >= 200 and < 300;

    public override string ToString() => $"{(int)Status} {Raw}";
}

/// <summary>Thin JSON client over the in-process API.</summary>
public sealed class ApiClient(HttpClient http, string? token = null)
{
    public const string SuperAdminEmail = "superadmin@inventory.com";
    public const string SuperAdminPassword = "SuperAdmin@123";

    public string? Token { get; } = token;

    public static async Task<ApiClient> LoginAsSuperAdminAsync(HttpClient http)
    {
        var res = await new ApiClient(http).PostAsync("/api/Auth/login", new { username = SuperAdminEmail, password = SuperAdminPassword });
        if (res.Status != HttpStatusCode.OK)
            throw new InvalidOperationException($"superadmin login failed: {res}");
        return new ApiClient(http, res.Body.GetProperty("token").GetString());
    }

    public Task<ApiResponse> GetAsync(string path) => SendAsync(HttpMethod.Get, path, null);

    public Task<ApiResponse> PostAsync(string path, object? body) => SendAsync(HttpMethod.Post, path, body);

    public Task<ApiResponse> DeleteAsync(string path) => SendAsync(HttpMethod.Delete, path, null);

    private async Task<ApiResponse> SendAsync(HttpMethod method, string path, object? body)
    {
        using var req = new HttpRequestMessage(method, path);
        if (body is not null)
            req.Content = JsonContent.Create(body);
        if (Token is not null)
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token);

        using var res = await http.SendAsync(req);
        var raw = await res.Content.ReadAsStringAsync();
        JsonElement json = default;
        if (!string.IsNullOrWhiteSpace(raw))
        {
            try { json = JsonDocument.Parse(raw).RootElement.Clone(); }
            catch (JsonException) { /* plain-text body */ }
        }
        return new ApiResponse(res.StatusCode, json, raw);
    }
}
