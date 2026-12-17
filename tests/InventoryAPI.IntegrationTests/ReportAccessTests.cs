using System.Net;
using InventoryAPI.Api.Security;
using InventoryAPI.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;

namespace InventoryAPI.IntegrationTests;

/// <summary>
/// Report files used to be downloadable by anyone. Now: a JWT, or a short-lived ticket issued to a
/// signed-in user for exactly that report (for window.open, which cannot send headers).
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class ReportAccessTests(ApiFactory factory) : IAsyncLifetime
{
    private const string SampleExport = "/api/reports/export?reportName=Sample&format=pdf";

    private ApiClient _api = null!;
    private readonly ApiClient _anonymous = new(factory.CreateClient());

    public async Task InitializeAsync() => _api = await ApiClient.LoginAsSuperAdminAsync(factory.CreateClient());

    public Task DisposeAsync() => Task.CompletedTask;

    [Theory]
    [InlineData("/api/reports/catalog")]
    [InlineData(SampleExport)]
    [InlineData("/api/reports/export?reportName=TrialBalance&format=excel")]
    public async Task Reports_need_a_signed_in_caller(string path)
        => Assert.Equal(HttpStatusCode.Unauthorized, (await _anonymous.GetAsync(path)).Status);

    [Fact]
    public async Task Reports_work_with_the_JWT_as_the_frontend_fetches_them()
    {
        Assert.Equal(HttpStatusCode.OK, (await _api.GetAsync("/api/reports/catalog")).Status);
        Assert.Equal(HttpStatusCode.OK, (await _api.GetAsync(SampleExport)).Status);
    }

    [Fact]
    public async Task Only_a_signed_in_user_can_get_a_ticket()
    {
        var res = await _anonymous.PostAsync("/api/reports/ticket", new { endpoint = "export", reportName = "Sample", format = "pdf" });
        Assert.Equal(HttpStatusCode.Unauthorized, res.Status);
    }

    [Fact]
    public async Task A_ticket_opens_exactly_the_report_it_was_issued_for()
    {
        var ticket = await TicketAsync("export", "Sample", "pdf", new() { ["FromDate"] = "2026-01-01" });

        // Same request, parameters in any order: opens without a JWT, as window.open would.
        var opened = await _anonymous.GetAsync($"/api/reports/export?format=pdf&FromDate=2026-01-01&reportName=Sample&ticket={Uri.EscapeDataString(ticket)}");
        Assert.Equal(HttpStatusCode.OK, opened.Status);

        // Anything else is refused: another report, another parameter value.
        Assert.Equal(HttpStatusCode.Unauthorized, (await _anonymous.GetAsync(
            $"/api/reports/export?reportName=TrialBalance&format=pdf&FromDate=2026-01-01&ticket={Uri.EscapeDataString(ticket)}")).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _anonymous.GetAsync(
            $"/api/reports/export?reportName=Sample&format=pdf&FromDate=2020-01-01&ticket={Uri.EscapeDataString(ticket)}")).Status);
    }

    [Fact]
    public async Task A_tampered_ticket_is_refused()
    {
        var ticket = await TicketAsync("export", "Sample", "pdf");
        var tampered = ticket[..^4] + (ticket[^4..] == "AAAA" ? "BBBB" : "AAAA");

        var res = await _anonymous.GetAsync($"{SampleExport}&ticket={Uri.EscapeDataString(tampered)}");
        Assert.Equal(HttpStatusCode.Unauthorized, res.Status);
    }

    [Fact]
    public async Task A_ticket_expires()
    {
        var shortLived = new ReportTickets(factory.Services.GetRequiredService<IDataProtectionProvider>(), TimeSpan.FromSeconds(1));
        var query = new Dictionary<string, string> { ["reportName"] = "Sample", ["format"] = "pdf" };
        var ticket = shortLived.Issue("user", "export", query);

        Assert.True(shortLived.IsValidFor(ticket, "export", query));
        await Task.Delay(TimeSpan.FromSeconds(2));
        Assert.False(shortLived.IsValidFor(ticket, "export", query));
    }

    [Fact]
    public async Task The_ticket_is_not_passed_on_to_the_report_as_a_parameter()
    {
        // TrialBalance takes FromDate/ToDate; an extra "ticket" parameter used to be forwarded too.
        var ticket = await TicketAsync("export", "TrialBalance", "excel");
        var res = await _anonymous.GetAsync($"/api/reports/export?reportName=TrialBalance&format=excel&ticket={Uri.EscapeDataString(ticket)}");
        Assert.Equal(HttpStatusCode.OK, res.Status);
    }

    private async Task<string> TicketAsync(string endpoint, string reportName, string format, Dictionary<string, string>? parameters = null)
    {
        var res = await _api.PostAsync("/api/reports/ticket", new { endpoint, reportName, format, parameters });
        Assert.True(res.IsSuccess, res.ToString());
        return res.Body.GetProperty("ticket").GetString()!;
    }
}
