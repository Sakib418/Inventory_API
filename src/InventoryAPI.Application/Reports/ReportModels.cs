using System;
using System.Collections.Generic;

namespace InventoryAPI.Application.Reports
{
    /// <summary>
    /// Output formats supported by the free (in-process) export path.
    /// This is intentionally separate from the SSRS format strings so the two
    /// paths never interfere with each other.
    /// </summary>
    public enum ExportFormat
    {
        Excel,
        Pdf,
        Word
    }

    /// <summary>Logical data type of a report column, drives formatting/alignment.</summary>
    public enum ReportColumnType
    {
        Text,
        Integer,
        Decimal,
        Date,
        DateTime
    }

    public enum ColumnAlign
    {
        Left,
        Center,
        Right
    }

    /// <summary>Overall document layout: a tabular list, or an invoice-style document.</summary>
    public enum ReportLayout
    {
        Table,
        Invoice
    }

    /// <summary>
    /// Describes a single column in a hand-crafted report layout.
    /// One <see cref="ReportColumn"/> per visible column lets each report
    /// control its own headers, formats, widths, alignment and totals.
    /// </summary>
    public class ReportColumn
    {
        /// <summary>
        /// Sentinel <see cref="Field"/> value for a 1-based sequence/row-number column
        /// (mirrors SSRS =RowNumber(Nothing)). Renderers fill it with the running index.
        /// </summary>
        public const string RowNumberField = "__row__";

        public ReportColumn(
            string field,
            string header,
            ReportColumnType type = ReportColumnType.Text,
            ColumnAlign? align = null,
            double? width = null,
            bool total = false,
            string? format = null)
        {
            Field = field;
            Header = header;
            Type = type;
            Align = align ?? DefaultAlign(type);
            Width = width;
            Total = total;
            Format = format ?? DefaultFormat(type);
        }

        /// <summary>Source field name as returned by the data source (case-insensitive).</summary>
        public string Field { get; }

        /// <summary>Column heading shown in the document.</summary>
        public string Header { get; }

        public ReportColumnType Type { get; }

        public ColumnAlign Align { get; }

        /// <summary>Relative width hint (used by PDF/Word). Null = auto.</summary>
        public double? Width { get; }

        /// <summary>When true, a column total is rendered in the footer row.</summary>
        public bool Total { get; }

        /// <summary>.NET format string applied to numeric/date values.</summary>
        public string? Format { get; }

        private static ColumnAlign DefaultAlign(ReportColumnType type) => type switch
        {
            ReportColumnType.Integer => ColumnAlign.Right,
            ReportColumnType.Decimal => ColumnAlign.Right,
            ReportColumnType.Date => ColumnAlign.Center,
            ReportColumnType.DateTime => ColumnAlign.Center,
            _ => ColumnAlign.Left
        };

        private static string? DefaultFormat(ReportColumnType type) => type switch
        {
            ReportColumnType.Integer => "#,##0",
            ReportColumnType.Decimal => "#,##0.00",
            ReportColumnType.Date => "dd-MMM-yyyy",
            ReportColumnType.DateTime => "dd-MMM-yyyy HH:mm",
            _ => null
        };
    }

    /// <summary>
    /// A single labelled value shown outside the main table (invoice header fields and
    /// totals/summary lines). The value is taken from the first data row.
    /// </summary>
    public class ReportField
    {
        public ReportField(string label, string field, ReportColumnType type = ReportColumnType.Text, string? format = null)
        {
            Label = label;
            Field = field;
            Type = type;
            Format = format;
        }

        public string Label { get; }
        public string Field { get; }
        public ReportColumnType Type { get; }
        public string? Format { get; }
    }

    /// <summary>
    /// A hand-crafted report definition: where the data comes from and how it is laid out.
    /// Add a new report by registering one of these in the report catalog.
    /// </summary>
    public class ReportDefinition
    {
        /// <summary>Overall layout. Defaults to a tabular list.</summary>
        public ReportLayout Layout { get; set; } = ReportLayout.Table;

        /// <summary>
        /// When set (Table layout only), rows are grouped by this field; each group gets a
        /// banner header and — when any column has <see cref="ReportColumn.Total"/> — a subtotal row.
        /// The grouped field is normally not also listed in <see cref="Columns"/>.
        /// </summary>
        public string? GroupByField { get; set; }

        /// <summary>
        /// Groups (by <see cref="GroupByField"/> value) that are results rather than sections, e.g.
        /// "Gross Profit" or the trial balance's "TOTAL": printed as a bold line with a rule above,
        /// with no banner and no subtotal.
        /// </summary>
        public HashSet<string> SummaryGroups { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Values from the first row printed with the parameters under the title (any layout), e.g.
        /// whose ledger a Ledger report is. Empty values are left out.
        /// </summary>
        public List<ReportField> HeaderFields { get; set; } = new();

        /// <summary>Invoice header fields (e.g. Invoice No, Date, Customer). Invoice layout only.</summary>
        public List<ReportField> MetaFields { get; set; } = new();

        /// <summary>Invoice totals/summary lines (e.g. Subtotal, VAT, Grand Total). Invoice layout only.</summary>
        public List<ReportField> SummaryFields { get; set; } = new();

        /// <summary>Logical report name used on the export endpoint (case-insensitive).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Title printed at the top of the document.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Stored procedure that returns the report rows. When null, the report is
        /// served from <see cref="StaticRows"/> instead (used by the Sample test report).
        /// </summary>
        public string? StoredProcedure { get; set; }

        public List<ReportColumn> Columns { get; set; } = new();

        /// <summary>
        /// Result-set field holding the company name (printed in the header). The SP
        /// reports return this on every row as "Company".
        /// </summary>
        public string CompanyField { get; set; } = "Company";

        /// <summary>Result-set field holding the company address block.</summary>
        public string CompanyAddressField { get; set; } = "Comapny_Address";

        /// <summary>Optional static rows for SP-less reports (e.g. the Sample report).</summary>
        public List<Dictionary<string, object?>>? StaticRows { get; set; }
    }

    /// <summary>Resolved report ready to be rendered: layout + data + header.</summary>
    public class ReportData
    {
        public string Title { get; set; } = string.Empty;
        public string? Company { get; set; }
        public string? CompanyAddress { get; set; }
        public List<ReportColumn> Columns { get; set; } = new();
        public List<Dictionary<string, object?>> Rows { get; set; } = new();

        /// <summary>
        /// The line under the title, as label → text, already worded for readers (e.g. "Period" →
        /// "01-Jan-2026 to 31-Dec-2026"); renderers print it as given.
        /// </summary>
        public Dictionary<string, string> Parameters { get; set; } = new();

        /// <summary>See <see cref="ReportDefinition.SummaryGroups"/>.</summary>
        public HashSet<string> SummaryGroups { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        public ReportLayout Layout { get; set; } = ReportLayout.Table;
        public string? GroupByField { get; set; }
        public List<ReportField> MetaFields { get; set; } = new();
        public List<ReportField> SummaryFields { get; set; } = new();
    }

    /// <summary>A generated document together with its filename and MIME type.</summary>
    public class ReportFile
    {
        public ReportFile(byte[] content, string fileName, string contentType)
        {
            Content = content;
            FileName = fileName;
            ContentType = contentType;
        }

        public byte[] Content { get; }
        public string FileName { get; }
        public string ContentType { get; }
    }

    /// <summary>Lightweight catalog entry returned by the /catalog endpoint.</summary>
    public class ReportDescriptor
    {
        public string Name { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public bool RequiresDatabase { get; set; }
    }
}
