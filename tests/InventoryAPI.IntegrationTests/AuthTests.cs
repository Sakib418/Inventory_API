using System.Net;
using InventoryAPI.IntegrationTests.Infrastructure;

namespace InventoryAPI.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class AuthTests(ApiFactory factory)
{
    private readonly ApiClient _anonymous = new(factory.CreateClient());

    [Theory]
    [InlineData("/api/Product/products")]
    [InlineData("/api/Product/categories")]
    [InlineData("/api/Product/brands")]
    [InlineData("/api/Product/Customer")]
    [InlineData("/api/Product/suppliers")]
    [InlineData("/api/Purchase/purchase")]
    [InlineData("/api/Sales/sales")]
    [InlineData("/api/Admin/companies")]
    [InlineData("/api/Menus/get-menus")]
    [InlineData("/api/Menus/dashboard")]
    [InlineData("/api/Auth/roles")]
    [InlineData("/api/AccountTransaction/paymentLedger")]
    public async Task Data_endpoints_require_a_token(string path)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _anonymous.GetAsync(path)).Status);

        var api = await ApiClient.LoginAsSuperAdminAsync(factory.CreateClient());
        Assert.Equal(HttpStatusCode.OK, (await api.GetAsync(path)).Status);
    }

    [Fact]
    public async Task Anonymous_writes_are_rejected()
    {
        var res = await _anonymous.PostAsync("/api/Product/brands", new { brandName = "anonymous" });
        Assert.Equal(HttpStatusCode.Unauthorized, res.Status);
    }

    [Fact]
    public async Task The_health_probe_stays_anonymous()
        => Assert.Equal(HttpStatusCode.OK, (await _anonymous.GetAsync("/health")).Status);

    [Fact]
    public async Task Anonymous_registration_cannot_choose_SuperAdmin()
    {
        var user = NewUser();
        var res = await _anonymous.PostAsync("/api/Auth/register", user.Body("SuperAdmin"));

        Assert.Equal(HttpStatusCode.OK, res.Status);
        Assert.Equal("User", await RoleOfAsync(user.Name));
    }

    [Fact]
    public async Task SuperAdmin_can_create_an_Admin_but_an_Admin_cannot_create_a_SuperAdmin()
    {
        var superAdmin = await ApiClient.LoginAsSuperAdminAsync(factory.CreateClient());
        var admin = NewUser();
        var created = await superAdmin.PostAsync("/api/Auth/register", admin.Body("Admin"));
        Assert.Equal(HttpStatusCode.OK, created.Status);
        Assert.Equal("Admin", await RoleOfAsync(admin.Name));

        var asAdmin = new ApiClient(factory.CreateClient(), created.Body.GetProperty("token").GetString());
        var escalation = NewUser();
        await asAdmin.PostAsync("/api/Auth/register", escalation.Body("SuperAdmin"));
        Assert.Equal("User", await RoleOfAsync(escalation.Name));
    }

    [Fact]
    public async Task Refresh_takes_tokens_from_the_body_not_the_query_string()
    {
        var login = await _anonymous.PostAsync("/api/Auth/login", new { username = ApiClient.SuperAdminEmail, password = ApiClient.SuperAdminPassword });
        var token = login.Body.GetProperty("token").GetString();
        var refreshToken = login.Body.GetProperty("refreshToken").GetString();

        var viaQuery = await _anonymous.PostAsync($"/api/Auth/refresh?token={token}&refreshToken={refreshToken}", null);
        Assert.NotEqual(HttpStatusCode.OK, viaQuery.Status);

        var viaBody = await _anonymous.PostAsync("/api/Auth/refresh", new { token, refreshToken });
        Assert.Equal(HttpStatusCode.OK, viaBody.Status);
        Assert.False(string.IsNullOrEmpty(viaBody.Body.GetProperty("token").GetString()));
    }

    private Task<string> RoleOfAsync(string userName) => factory.Db.ScalarAsync<string>("""
        SELECT r.Name FROM AspNetUsers u
        JOIN AspNetUserRoles ur ON ur.UserId = u.Id
        JOIN AspNetRoles r ON r.Id = ur.RoleId
        WHERE u.UserName = @userName
        """, new { userName });

    private static NewUserRequest NewUser() => new("u" + Guid.NewGuid().ToString("N")[..10]);

    private sealed record NewUserRequest(string Name)
    {
        public object Body(string role) => new
        {
            username = Name,
            email = $"{Name}@example.test",
            password = "Test@12345",
            fullName = "Integration Test",
            role,
        };
    }
}
