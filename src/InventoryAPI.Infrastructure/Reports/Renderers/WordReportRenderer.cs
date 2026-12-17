using System;
using System.IO;
using System.Linq;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using InventoryAPI.Application.Interfaces;
using InventoryAPI.Application.Reports;

namespace InventoryAPI.Infrastructure.Reports.Renderers
{
    /// <summary>Renders a report to a .docx file using DocumentFormat.OpenXml (MIT licensed).</summary>
    public class WordReportRenderer : IReportRenderer
    {
        private const string HeaderFill = "336699";
        private const string GroupFill = "DDE6F0";

        public ExportFormat Format => ExportFormat.Word;
        public string FileExtension => "docx";
        public string ContentType => "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

        public byte[] Render(ReportData data)
        {
            // Portrait to match the SSRS RDL designs; landscape for wide tabular reports.
            bool landscape = data.Layout == ReportLayout.Table && data.Columns.Count > 6;

            using var stream = new MemoryStream();
            using (var doc = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document))
            {
                var mainPart = doc.AddMainDocumentPart();
                mainPart.Document = new Document();
                var body = mainPart.Document.AppendChild(new Body());

                var pageSize = landscape
                    ? new PageSize { Width = 16838U, Height = 11906U, Orient = PageOrientationValues.Landscape }
                    : new PageSize { Width = 11906U, Height = 16838U };
                body.AppendChild(new SectionProperties(pageSize));

                // Document header
                if (!string.IsNullOrWhiteSpace(data.Company))
                    body.InsertBefore(HeadingParagraph(data.Company!, 28), body.LastChild);
                body.InsertBefore(HeadingParagraph(data.Title, 22), body.LastChild);
                if (!string.IsNullOrWhiteSpace(data.CompanyAddress))
                    body.InsertBefore(TextParagraph(data.CompanyAddress!.Replace("\r\n", "  |  ").Replace("\n", "  |  "), 16, italic: true), body.LastChild);
                if (data.Parameters.Count > 0)
                    body.InsertBefore(TextParagraph(string.Join("    ", data.Parameters.Select(kv => $"{kv.Key}: {kv.Value}")), 16, italic: true), body.LastChild);

                if (data.Layout == ReportLayout.Invoice)
                    WriteInvoice(body, data);
                else
                    body.InsertBefore(BuildTable(data), body.LastChild);
            }

            return stream.ToArray();
        }

        private static Table BuildTable(ReportData data)
        {
            var table = NewTable();
            int colCount = data.Columns.Count;

            // Header row
            var headerRow = new TableRow();
            foreach (var col in data.Columns)
                headerRow.AppendChild(BuildCell(col.Header, JustificationValues.Center, bold: true, fill: HeaderFill, white: true));
            table.AppendChild(headerRow);

            bool hasTotals = ReportLayoutHelper.HasAnyTotal(data.Columns);
            bool grouped = !string.IsNullOrEmpty(data.GroupByField);
            int rowNumber = 0;

            foreach (var group in ReportLayoutHelper.GroupRows(data))
            {
                if (group.IsSummary)
                {
                    foreach (var dataRow in group.Rows)
                    {
                        var tr = new TableRow();
                        foreach (var col in data.Columns)
                            tr.AppendChild(BuildCell(ReportValue.Display(ReportLayoutHelper.CellRaw(dataRow, col, 0), col),
                                ToJustification(col.Align), bold: true));
                        table.AppendChild(tr);
                    }
                    continue;
                }

                if (grouped && group.Key != null)
                    table.AppendChild(BannerRow(string.IsNullOrWhiteSpace(group.Key) ? "(none)" : group.Key, colCount));

                foreach (var dataRow in group.Rows)
                {
                    rowNumber++;
                    var tr = new TableRow();
                    foreach (var col in data.Columns)
                    {
                        var raw = ReportLayoutHelper.CellRaw(dataRow, col, rowNumber);
                        tr.AppendChild(BuildCell(ReportValue.Display(raw, col), ToJustification(col.Align)));
                    }
                    table.AppendChild(tr);
                }

                if (hasTotals && grouped)
                    table.AppendChild(TotalsRow(data, ReportLayoutHelper.SumColumns(data.Columns, group.Rows)));
            }

            if (hasTotals && !grouped)
                table.AppendChild(TotalsRow(data, ReportLayoutHelper.SumColumns(data.Columns, data.Rows)));

            return table;
        }

        private static void WriteInvoice(Body body, ReportData data)
        {
            var first = data.Rows.FirstOrDefault();

            if (first != null && data.MetaFields.Count > 0)
            {
                foreach (var field in data.MetaFields)
                {
                    var value = ReportLayoutHelper.DisplayField(ReportLayoutHelper.FieldValue(first, field.Field), field);
                    body.InsertBefore(LabelValueParagraph(field.Label, value), body.LastChild);
                }
                body.InsertBefore(TextParagraph(" ", 8), body.LastChild);
            }

            // Line items
            var table = NewTable();
            var headerRow = new TableRow();
            foreach (var col in data.Columns)
                headerRow.AppendChild(BuildCell(col.Header, JustificationValues.Center, bold: true, fill: HeaderFill, white: true));
            table.AppendChild(headerRow);

            int rowNumber = 0;
            foreach (var dataRow in data.Rows)
            {
                rowNumber++;
                var tr = new TableRow();
                foreach (var col in data.Columns)
                {
                    var raw = ReportLayoutHelper.CellRaw(dataRow, col, rowNumber);
                    tr.AppendChild(BuildCell(ReportValue.Display(raw, col), ToJustification(col.Align)));
                }
                table.AppendChild(tr);
            }
            body.InsertBefore(table, body.LastChild);

            // Summary (right aligned)
            if (first != null && data.SummaryFields.Count > 0)
            {
                body.InsertBefore(TextParagraph(" ", 8), body.LastChild);
                foreach (var field in data.SummaryFields)
                {
                    var value = ReportLayoutHelper.DisplayField(ReportLayoutHelper.FieldValue(first, field.Field), field);
                    var para = LabelValueParagraph(field.Label, value);
                    para.ParagraphProperties = new ParagraphProperties(new Justification { Val = JustificationValues.Right });
                    body.InsertBefore(para, body.LastChild);
                }
            }
        }

        private static Table NewTable()
        {
            var table = new Table();
            table.AppendChild(new TableProperties(
                new TableBorders(
                    new TopBorder { Val = BorderValues.Single, Size = 4 },
                    new BottomBorder { Val = BorderValues.Single, Size = 4 },
                    new LeftBorder { Val = BorderValues.Single, Size = 4 },
                    new RightBorder { Val = BorderValues.Single, Size = 4 },
                    new InsideHorizontalBorder { Val = BorderValues.Single, Size = 4 },
                    new InsideVerticalBorder { Val = BorderValues.Single, Size = 4 }),
                new TableWidth { Width = "5000", Type = TableWidthUnitValues.Pct }));
            return table;
        }

        private static TableRow BannerRow(string text, int colSpan)
        {
            var runProps = new RunProperties(new Bold());
            var run = new Run();
            run.AppendChild(runProps);
            run.AppendChild(new Text(text) { Space = SpaceProcessingModeValues.Preserve });

            var cellProps = new TableCellProperties(
                new GridSpan { Val = colSpan },
                new Shading { Val = ShadingPatternValues.Clear, Fill = GroupFill });

            return new TableRow(new TableCell(cellProps,
                new Paragraph(new ParagraphProperties(new Justification { Val = JustificationValues.Left }), run)));
        }

        private static TableRow TotalsRow(ReportData data, decimal?[] totals)
        {
            var tr = new TableRow();
            for (int c = 0; c < data.Columns.Count; c++)
            {
                var col = data.Columns[c];
                string text = totals[c].HasValue
                    ? totals[c]!.Value.ToString(col.Format ?? "#,##0.00")
                    : (c == 0 ? "Total" : string.Empty);
                var align = totals[c].HasValue ? ToJustification(col.Align) : JustificationValues.Left;
                tr.AppendChild(BuildCell(text, align, bold: true));
            }
            return tr;
        }

        private static TableCell BuildCell(string text, JustificationValues align, bool bold = false, string? fill = null, bool white = false)
        {
            var runProps = new RunProperties();
            if (bold) runProps.AppendChild(new Bold());
            if (white) runProps.AppendChild(new Color { Val = "FFFFFF" });

            var run = new Run();
            run.AppendChild(runProps.CloneNode(true));
            run.AppendChild(new Text(text) { Space = SpaceProcessingModeValues.Preserve });

            var paragraph = new Paragraph(
                new ParagraphProperties(new Justification { Val = align }),
                run);

            var cellProps = new TableCellProperties();
            if (fill != null)
                cellProps.AppendChild(new Shading { Val = ShadingPatternValues.Clear, Fill = fill });

            return new TableCell(cellProps, paragraph);
        }

        private static Paragraph LabelValueParagraph(string label, string value)
        {
            var labelRun = new Run(new RunProperties(new Bold()), new Text(label + ": ") { Space = SpaceProcessingModeValues.Preserve });
            var valueRun = new Run(new Text(value) { Space = SpaceProcessingModeValues.Preserve });
            return new Paragraph(labelRun, valueRun);
        }

        private static Paragraph HeadingParagraph(string text, int halfPoints)
            => new(
                new ParagraphProperties(new Justification { Val = JustificationValues.Center }),
                new Run(
                    new RunProperties(new Bold(), new FontSize { Val = halfPoints.ToString() }),
                    new Text(text) { Space = SpaceProcessingModeValues.Preserve }));

        private static Paragraph TextParagraph(string text, int halfPoints, bool italic = false)
        {
            var runProps = new RunProperties(new FontSize { Val = halfPoints.ToString() });
            if (italic) runProps.AppendChild(new Italic());
            return new Paragraph(
                new ParagraphProperties(new Justification { Val = JustificationValues.Center }),
                new Run(runProps, new Text(text) { Space = SpaceProcessingModeValues.Preserve }));
        }

        private static JustificationValues ToJustification(ColumnAlign align) => align switch
        {
            ColumnAlign.Right => JustificationValues.Right,
            ColumnAlign.Center => JustificationValues.Center,
            _ => JustificationValues.Left
        };
    }
}
