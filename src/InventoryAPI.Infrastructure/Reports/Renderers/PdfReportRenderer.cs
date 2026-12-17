using System;
using System.Linq;
using InventoryAPI.Application.Interfaces;
using InventoryAPI.Application.Reports;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace InventoryAPI.Infrastructure.Reports.Renderers
{
    /// <summary>
    /// Renders a report to PDF using QuestPDF. Uses the free Community license,
    /// which covers organisations under $1M USD annual revenue. The license is set
    /// once below; pure-managed, so it runs on Azure App Service with no VM.
    /// </summary>
    public class PdfReportRenderer : IReportRenderer
    {
        static PdfReportRenderer()
        {
            QuestPDF.Settings.License = LicenseType.Community;
        }

        public ExportFormat Format => ExportFormat.Pdf;
        public string FileExtension => "pdf";
        public string ContentType => "application/pdf";

        public byte[] Render(ReportData data)
        {
            // Match the SSRS RDL designs (A4 portrait); widen to landscape only when a
            // tabular report has many columns and would otherwise be cramped.
            bool landscape = data.Layout == ReportLayout.Table && data.Columns.Count > 6;

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(landscape ? PageSizes.A4.Landscape() : PageSizes.A4);
                    page.Margin(25);
                    page.DefaultTextStyle(x => x.FontSize(9));

                    page.Header().Element(c => ComposeHeader(c, data));
                    page.Content().PaddingVertical(8).Element(c =>
                    {
                        if (data.Layout == ReportLayout.Invoice)
                            ComposeInvoice(c, data);
                        else
                            ComposeTable(c, data);
                    });

                    page.Footer().AlignRight().Text(t =>
                    {
                        t.Span("Page ");
                        t.CurrentPageNumber();
                        t.Span(" / ");
                        t.TotalPages();
                    });
                });
            });

            return document.GeneratePdf();
        }

        private static void ComposeTable(IContainer container, ReportData data)
        {
            bool hasTotals = ReportLayoutHelper.HasAnyTotal(data.Columns);
            bool grouped = !string.IsNullOrEmpty(data.GroupByField);
            int colCount = data.Columns.Count;
            int rowNumber = 0;

            container.Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    foreach (var col in data.Columns)
                        columns.RelativeColumn((float)(col.Width ?? 1.5));
                });

                table.Header(header =>
                {
                    foreach (var col in data.Columns)
                    {
                        header.Cell()
                            .Background(Colors.Blue.Darken2)
                            .Padding(4)
                            .ApplyAlign(col.Align)
                            .Text(col.Header)
                            .FontColor(Colors.White).SemiBold();
                    }
                });

                foreach (var group in ReportLayoutHelper.GroupRows(data))
                {
                    if (group.IsSummary)
                    {
                        foreach (var dataRow in group.Rows)
                            foreach (var col in data.Columns)
                                table.Cell()
                                    .BorderTop(1).BorderColor(Colors.Grey.Darken1)
                                    .Padding(4)
                                    .ApplyAlign(col.Align)
                                    .Text(ReportValue.Display(ReportLayoutHelper.CellRaw(dataRow, col, 0), col)).SemiBold();
                        continue;
                    }

                    if (grouped && group.Key != null)
                    {
                        table.Cell().ColumnSpan((uint)colCount)
                            .Background(Colors.Blue.Lighten4)
                            .Padding(4)
                            .Text(string.IsNullOrWhiteSpace(group.Key) ? "(none)" : group.Key).SemiBold();
                    }

                    foreach (var dataRow in group.Rows)
                    {
                        rowNumber++;
                        var background = rowNumber % 2 == 0 ? Colors.Grey.Lighten4 : Colors.White;
                        foreach (var col in data.Columns)
                        {
                            var raw = ReportLayoutHelper.CellRaw(dataRow, col, rowNumber);
                            table.Cell()
                                .Background(background)
                                .BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2)
                                .Padding(3)
                                .ApplyAlign(col.Align)
                                .Text(ReportValue.Display(raw, col));
                        }
                    }

                    if (hasTotals && grouped)
                        ComposeTotalsRow(table, data, ReportLayoutHelper.SumColumns(data.Columns, group.Rows));
                }

                if (hasTotals && !grouped)
                    ComposeTotalsRow(table, data, ReportLayoutHelper.SumColumns(data.Columns, data.Rows));
            });
        }

        private static void ComposeTotalsRow(TableDescriptor table, ReportData data, decimal?[] totals)
        {
            for (int c = 0; c < data.Columns.Count; c++)
            {
                var col = data.Columns[c];
                var text = totals[c].HasValue
                    ? totals[c]!.Value.ToString(col.Format ?? "#,##0.00")
                    : (c == 0 ? "Total" : string.Empty);

                table.Cell()
                    .BorderTop(1).BorderColor(Colors.Grey.Darken1)
                    .Padding(4)
                    .ApplyAlign(c == 0 && !totals[c].HasValue ? ColumnAlign.Left : col.Align)
                    .Text(text).SemiBold();
            }
        }

        private static void ComposeInvoice(IContainer container, ReportData data)
        {
            var first = data.Rows.FirstOrDefault();

            container.Column(stack =>
            {
                // Meta block
                if (first != null && data.MetaFields.Count > 0)
                {
                    stack.Item().PaddingBottom(6).Row(row =>
                    {
                        row.RelativeItem().Column(col =>
                        {
                            foreach (var field in data.MetaFields)
                            {
                                var value = ReportLayoutHelper.DisplayField(
                                    ReportLayoutHelper.FieldValue(first, field.Field), field);
                                col.Item().Text(t =>
                                {
                                    t.Span($"{field.Label}: ").SemiBold();
                                    t.Span(value);
                                });
                            }
                        });
                    });
                }

                // Line items
                stack.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        foreach (var col in data.Columns)
                            columns.RelativeColumn((float)(col.Width ?? 1.5));
                    });

                    table.Header(header =>
                    {
                        foreach (var col in data.Columns)
                        {
                            header.Cell()
                                .Background(Colors.Blue.Darken2)
                                .Padding(4)
                                .ApplyAlign(col.Align)
                                .Text(col.Header)
                                .FontColor(Colors.White).SemiBold();
                        }
                    });

                    int rowNumber = 0;
                    foreach (var dataRow in data.Rows)
                    {
                        rowNumber++;
                        foreach (var col in data.Columns)
                        {
                            var raw = ReportLayoutHelper.CellRaw(dataRow, col, rowNumber);
                            table.Cell()
                                .BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2)
                                .Padding(3)
                                .ApplyAlign(col.Align)
                                .Text(ReportValue.Display(raw, col));
                        }
                    }
                });

                // Summary block (right aligned)
                if (first != null && data.SummaryFields.Count > 0)
                {
                    stack.Item().PaddingTop(8).AlignRight().Width(220).Column(col =>
                    {
                        foreach (var field in data.SummaryFields)
                        {
                            var value = ReportLayoutHelper.DisplayField(
                                ReportLayoutHelper.FieldValue(first, field.Field), field);
                            col.Item().Row(line =>
                            {
                                line.RelativeItem().Text($"{field.Label}:").SemiBold();
                                line.ConstantItem(110).AlignRight().Text(value);
                            });
                        }
                    });
                }
            });
        }

        private static void ComposeHeader(IContainer container, ReportData data)
        {
            container.Column(col =>
            {
                if (!string.IsNullOrWhiteSpace(data.Company))
                    col.Item().Text(data.Company).FontSize(15).Bold();

                col.Item().Text(data.Title).FontSize(12).SemiBold();

                if (!string.IsNullOrWhiteSpace(data.CompanyAddress))
                    col.Item().Text(data.CompanyAddress).FontSize(8).FontColor(Colors.Grey.Darken1);

                var paramText = data.Parameters.Count > 0
                    ? string.Join("    ", data.Parameters.Select(kv => $"{kv.Key}: {kv.Value}"))
                    : null;
                if (!string.IsNullOrEmpty(paramText))
                    col.Item().PaddingTop(2).Text(paramText).FontSize(8).Italic();
            });
        }
    }

    internal static class QuestPdfAlignmentExtensions
    {
        /// <summary>Applies a report column alignment to a QuestPDF container.</summary>
        public static IContainer ApplyAlign(this IContainer container, ColumnAlign align) => align switch
        {
            ColumnAlign.Right => container.AlignRight(),
            ColumnAlign.Center => container.AlignCenter(),
            _ => container.AlignLeft()
        };
    }
}
