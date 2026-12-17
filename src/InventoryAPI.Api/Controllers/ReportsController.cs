using InventoryAPI.Api.Security;
using InventoryAPI.Application.Exceptions;
using InventoryAPI.Application.Interfaces;
using InventoryAPI.Application.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Security.Claims;

namespace InventoryAPI.Api.Controllers
{
    /// <summary>
    /// Report files, generated in-process from the report catalog (Excel, PDF, Word); there is no
    /// report server. Every endpoint needs a signed-in caller: the catalog and the ticket endpoint
    /// through the global JWT policy; <c>export</c> accepts either the JWT or a short-lived ticket
    /// for exactly that report (see <see cref="ReportTickets"/>), for links that cannot send headers.
    /// </summary>
    [ApiController]
    [Route("api/reports")]
    public class ReportsController : ControllerBase
    {
        /// <summary>Query keys that select the report rather than parameterise it.</summary>
        private static readonly HashSet<string> NonParameterKeys =
            new(StringComparer.OrdinalIgnoreCase) { "reportName", "format", ReportTickets.QueryKey };

        private readonly IDocumentExportService _exportService;
        private readonly ReportTickets _tickets;

        public ReportsController(IDocumentExportService exportService, ReportTickets tickets)
        {
            _exportService = exportService;
            _tickets = tickets;
        }

        /// <summary>
        /// Issues a ticket for one report request, to be appended as <c>&amp;ticket=…</c> to an
        /// <c>export</c> URL with exactly the same reportName, format and parameters. Valid for
        /// <see cref="ReportTickets.Lifetime"/>.
        /// </summary>
        [HttpPost("ticket")]
        public IActionResult IssueTicket([FromBody] ReportTicketRequest request)
        {
            var endpoint = string.IsNullOrWhiteSpace(request.Endpoint) ? "export" : request.Endpoint.Trim().ToLowerInvariant();
            if (endpoint != "export")
                return BadRequest(new { error = "endpoint must be 'export'." });
            if (string.IsNullOrWhiteSpace(request.ReportName))
                return BadRequest(new { error = "reportName is required." });

            var query = new List<KeyValuePair<string, string>> { new("reportName", request.ReportName) };
            if (!string.IsNullOrEmpty(request.Format))
                query.Add(new("format", request.Format));
            foreach (var (key, value) in request.Parameters ?? new())
                query.Add(new(key, value ?? string.Empty));

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var ticket = _tickets.Issue(userId, endpoint, query);
            return Ok(new { ticket, expiresInSeconds = (int)_tickets.Lifetime.TotalSeconds });
        }

        /// <summary>
        /// Lists the reports available through the free (non-SSRS) export path.
        /// </summary>
        [HttpGet("catalog")]
        public IActionResult GetCatalog() => Ok(_exportService.GetCatalog());

        /// <summary>
        /// Report export (Excel/PDF/Word), generated in-process from the report catalog.
        /// Example: /api/reports/export?reportName=Sample&amp;format=excel
        /// Example: /api/reports/export?reportName=SalesDetails&amp;format=pdf&amp;FromDate=2026-01-01&amp;ToDate=2026-12-31
        /// </summary>
        [HttpGet("export")]
        [AllowAnonymous, ReportAccess("export")]
        public async Task<IActionResult> ExportReport([FromQuery] string reportName, [FromQuery] string format = "excel")
        {
            if (string.IsNullOrEmpty(reportName))
                return BadRequest("reportName is required");

            if (!TryParseFormat(format, out var exportFormat))
                return BadRequest($"Unsupported format '{format}'. Use excel, pdf or word.");

            // Everything except reportName/format/ticket is treated as a report parameter.
            var parameters = HttpContext.Request.Query
                .Where(q => !NonParameterKeys.Contains(q.Key))
                .ToDictionary(q => q.Key, q => q.Value.ToString());

            try
            {
                var report = await _exportService.GenerateAsync(reportName, parameters, exportFormat);
                return File(report.Content, report.ContentType, report.FileName);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (BusinessRuleException ex)
            {
                // The report's procedure rejected its parameters (e.g. an unknown RefType).
                return BadRequest(new { error = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error generating report: {ex.Message}");
            }
        }

        /// <summary>Body of <c>POST /api/reports/ticket</c>.</summary>
        public sealed class ReportTicketRequest
        {
            /// <summary>Always <c>export</c> (the default when omitted).</summary>
            public string? Endpoint { get; set; }
            public string? ReportName { get; set; }
            public string? Format { get; set; }
            /// <summary>Every other query parameter the report URL will carry, e.g. FromDate.</summary>
            public Dictionary<string, string?>? Parameters { get; set; }
        }

        private static bool TryParseFormat(string format, out ExportFormat result)
        {
            switch (format?.Trim().ToLowerInvariant())
            {
                case "excel":
                case "xlsx":
                    result = ExportFormat.Excel;
                    return true;
                case "pdf":
                    result = ExportFormat.Pdf;
                    return true;
                case "word":
                case "docx":
                    result = ExportFormat.Word;
                    return true;
                default:
                    result = ExportFormat.Excel;
                    return false;
            }
        }
    }
}
