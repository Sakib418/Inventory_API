using InventoryAPI.Domain.Common;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using InventoryAPI.Application.Interfaces;
using InventoryAPI.Application.Reports;
using InventoryAPI.Infrastructure.Persistence;

namespace InventoryAPI.Infrastructure.Services
{
    /// <summary>
    /// Free, in-process report export. Resolves a report definition from the catalog,
    /// pulls its rows (from a stored procedure or static sample data), and renders the
    /// chosen format. Independent of SSRS — both paths coexist.
    /// </summary>
    public class DocumentExportService : IDocumentExportService
    {
        private readonly IReportCatalog _catalog;
        private readonly SqlHelper _sqlHelper;
        private readonly Dictionary<ExportFormat, IReportRenderer> _renderers;

        public DocumentExportService(
            IReportCatalog catalog,
            SqlHelper sqlHelper,
            IEnumerable<IReportRenderer> renderers)
        {
            _catalog = catalog;
            _sqlHelper = sqlHelper;
            _renderers = renderers.ToDictionary(r => r.Format);
        }

        public IReadOnlyList<ReportDescriptor> GetCatalog()
            => _catalog.All()
                .Select(d => new ReportDescriptor
                {
                    Name = d.Name,
                    Title = d.Title,
                    RequiresDatabase = !string.IsNullOrEmpty(d.StoredProcedure)
                })
                .ToList();

        public async Task<ReportFile> GenerateAsync(
            string reportName,
            IDictionary<string, string> parameters,
            ExportFormat format)
        {
            var definition = _catalog.Find(reportName)
                ?? throw new KeyNotFoundException($"Unknown report '{reportName}'.");

            if (!_renderers.TryGetValue(format, out var renderer))
                throw new NotSupportedException($"Export format '{format}' is not supported.");

            var rows = definition.StoredProcedure != null
                ? await _sqlHelper.ExecuteSpRowsAsync(definition.StoredProcedure, parameters)
                : (definition.StaticRows ?? new List<Dictionary<string, object?>>());

            var reportData = BuildReportData(definition, rows, parameters);

            var content = renderer.Render(reportData);
            var timestamp = BusinessClock.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
            var fileName = $"{definition.Name}_{timestamp}.{renderer.FileExtension}";

            return new ReportFile(content, fileName, renderer.ContentType);
        }

        private static ReportData BuildReportData(
            ReportDefinition definition,
            List<Dictionary<string, object?>> rows,
            IDictionary<string, string> parameters)
        {
            var data = new ReportData
            {
                Title = definition.Title,
                Columns = ResolveColumnHeaders(definition.Columns, parameters),
                Rows = rows,
                Parameters = HeaderLine(definition, parameters, rows.FirstOrDefault()),
                Layout = definition.Layout,
                GroupByField = definition.GroupByField,
                SummaryGroups = definition.SummaryGroups,
                // An invoice prints "Address:" with nothing after it for a walk-in customer; leave
                // out header fields this document has no value for.
                MetaFields = definition.MetaFields
                    .Where(f => !string.IsNullOrWhiteSpace(Convert.ToString(
                        rows.FirstOrDefault()?.GetValueOrDefault(f.Field), CultureInfo.InvariantCulture)))
                    .ToList(),
                SummaryFields = definition.SummaryFields
            };

            // Lift the company header (printed once) out of the first row, if present.
            var first = rows.FirstOrDefault();
            if (first != null)
            {
                if (first.TryGetValue(definition.CompanyField, out var company) && company is not null)
                    data.Company = Convert.ToString(company, CultureInfo.InvariantCulture);
                if (first.TryGetValue(definition.CompanyAddressField, out var address) && address is not null)
                    data.CompanyAddress = Convert.ToString(address, CultureInfo.InvariantCulture);
            }

            return data;
        }

        /// <summary>
        /// The line under the title, worded for readers: "Period: 01-Jan-2026 to 31-Dec-2026",
        /// "As on: 31-Dec-2026", "Party: Customers", plus the definition's header fields (whose
        /// ledger it is). It used to echo raw query keys ("FromDate: 2026-01-01 ToDate: …").
        /// Row ids (SaleID, RefID, …) only select the record and are left out.
        /// </summary>
        private static Dictionary<string, string> HeaderLine(
            ReportDefinition definition, IDictionary<string, string>? parameters, Dictionary<string, object?>? firstRow)
        {
            var line = new Dictionary<string, string>();
            var p = new Dictionary<string, string>(parameters ?? new Dictionary<string, string>(), StringComparer.OrdinalIgnoreCase);

            foreach (var field in definition.HeaderFields)
            {
                var value = Convert.ToString(firstRow?.GetValueOrDefault(field.Field), CultureInfo.InvariantCulture);
                if (!string.IsNullOrWhiteSpace(value))
                    line[field.Label] = value.Trim();
            }

            if (p.Remove("RefType", out var refType) && !string.IsNullOrWhiteSpace(refType))
                line["Party"] = refType switch
                {
                    var t when t.Equals("Customer", StringComparison.OrdinalIgnoreCase) => "Customers",
                    var t when t.Equals("Supplier", StringComparison.OrdinalIgnoreCase) => "Suppliers",
                    var t when t.Equals("GL", StringComparison.OrdinalIgnoreCase) => "Ledger accounts",
                    var t => t,
                };

            p.Remove("FromDate", out var from);
            p.Remove("ToDate", out var to);
            if (!string.IsNullOrWhiteSpace(from) && !string.IsNullOrWhiteSpace(to))
                line["Period"] = $"{ReadableDate(from)} to {ReadableDate(to)}";
            else if (!string.IsNullOrWhiteSpace(from))
                line["From"] = ReadableDate(from);
            else if (!string.IsNullOrWhiteSpace(to))
                line["Up to"] = ReadableDate(to);

            foreach (var key in new[] { "AsOnDate", "AsOfDate" })
                if (p.Remove(key, out var asOn) && !string.IsNullOrWhiteSpace(asOn))
                    line["As on"] = ReadableDate(asOn);

            foreach (var (key, value) in p)
            {
                if (key.EndsWith("ID", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(value))
                    continue;
                line[Regex.Replace(key, "(?<=[a-z])(?=[A-Z])", " ")] = value; // "PartyType" -> "Party Type"
            }
            return line;
        }

        private static string ReadableDate(string value)
            => DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
                ? d.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture)
                : value;

        /// <summary>
        /// Substitutes <c>{ParamName}</c> tokens in column headers with the matching
        /// request parameter value (mirrors SSRS headers such as
        /// <c>=Parameters!RefType.Value &amp; " Name"</c>, e.g. the Aging report's
        /// "Customer Name" / "Supplier Name" column). Columns are cloned only when a
        /// substitution is needed so the catalog's shared definition is never mutated;
        /// unmatched tokens are left untouched.
        /// </summary>
        private static List<ReportColumn> ResolveColumnHeaders(
            List<ReportColumn> columns,
            IDictionary<string, string>? parameters)
        {
            if (parameters == null || parameters.Count == 0
                || !columns.Any(c => c.Header.Contains('{')))
                return columns;

            return columns
                .Select(c =>
                {
                    var header = Regex.Replace(c.Header, @"\{(\w+)\}", m =>
                    {
                        var match = parameters.FirstOrDefault(kv =>
                            kv.Key.Equals(m.Groups[1].Value, StringComparison.OrdinalIgnoreCase));
                        return match.Key != null ? match.Value : m.Value;
                    });

                    return header == c.Header
                        ? c
                        : new ReportColumn(c.Field, header, c.Type, c.Align, c.Width, c.Total, c.Format);
                })
                .ToList();
        }
    }
}
