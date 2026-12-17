using System;
using System.IO;
using System.Linq;
using ClosedXML.Excel;
using InventoryAPI.Application.Interfaces;
using InventoryAPI.Application.Reports;

namespace InventoryAPI.Infrastructure.Reports.Renderers
{
    /// <summary>Renders a report to an .xlsx workbook using ClosedXML (MIT licensed).</summary>
    public class ExcelReportRenderer : IReportRenderer
    {
        private static readonly XLColor HeaderFill = XLColor.FromArgb(0x33, 0x66, 0x99);
        private static readonly XLColor GroupFill = XLColor.FromArgb(0xDD, 0xE6, 0xF0);

        public ExportFormat Format => ExportFormat.Excel;
        public string FileExtension => "xlsx";
        public string ContentType => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        public byte[] Render(ReportData data)
        {
            using var workbook = new XLWorkbook();
            var ws = workbook.Worksheets.Add("Report");

            int colCount = Math.Max(data.Columns.Count, 2);
            int row = 1;

            WriteDocumentHeader(ws, data, colCount, ref row);
            row++; // spacer

            if (data.Layout == ReportLayout.Invoice)
                WriteInvoice(ws, data, ref row);
            else
                WriteTable(ws, data, ref row);

            ws.Columns().AdjustToContents();
            foreach (var column in ws.ColumnsUsed())
                if (column.Width > 60) column.Width = 60;

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        private static void WriteDocumentHeader(IXLWorksheet ws, ReportData data, int colCount, ref int row)
        {
            var titleCell = ws.Cell(row, 1);
            titleCell.Value = string.IsNullOrWhiteSpace(data.Company) ? data.Title : data.Company;
            titleCell.Style.Font.Bold = true;
            titleCell.Style.Font.FontSize = 14;
            ws.Range(row, 1, row, colCount).Merge();
            row++;

            if (!string.IsNullOrWhiteSpace(data.Company))
            {
                var subtitle = ws.Cell(row, 1);
                subtitle.Value = data.Title;
                subtitle.Style.Font.Bold = true;
                ws.Range(row, 1, row, colCount).Merge();
                row++;
            }

            if (!string.IsNullOrWhiteSpace(data.CompanyAddress))
            {
                var addr = ws.Cell(row, 1);
                addr.Value = data.CompanyAddress!.Replace("\r\n", " | ").Replace("\n", " | ");
                ws.Range(row, 1, row, colCount).Merge();
                row++;
            }

            var paramText = BuildParameterText(data);
            if (!string.IsNullOrEmpty(paramText))
            {
                var p = ws.Cell(row, 1);
                p.Value = paramText;
                p.Style.Font.Italic = true;
                ws.Range(row, 1, row, colCount).Merge();
                row++;
            }
        }

        private static void WriteTable(IXLWorksheet ws, ReportData data, ref int row)
        {
            // Header row
            int headerRow = row;
            for (int c = 0; c < data.Columns.Count; c++)
            {
                var cell = ws.Cell(headerRow, c + 1);
                cell.Value = data.Columns[c].Header;
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = HeaderFill;
                cell.Style.Font.FontColor = XLColor.White;
                cell.Style.Alignment.Horizontal = ToXlAlign(data.Columns[c].Align);
                cell.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
            }
            row++;

            bool hasTotals = ReportLayoutHelper.HasAnyTotal(data.Columns);
            bool grouped = !string.IsNullOrEmpty(data.GroupByField);
            int rowNumber = 0;

            foreach (var group in ReportLayoutHelper.GroupRows(data))
            {
                if (group.IsSummary)
                {
                    foreach (var dataRow in group.Rows)
                    {
                        for (int c = 0; c < data.Columns.Count; c++)
                        {
                            var col = data.Columns[c];
                            var cell = ws.Cell(row, c + 1);
                            WriteValue(cell, ReportLayoutHelper.CellRaw(dataRow, col, 0), col);
                            cell.Style.Alignment.Horizontal = ToXlAlign(col.Align);
                            cell.Style.Font.Bold = true;
                            cell.Style.Border.TopBorder = XLBorderStyleValues.Thin;
                        }
                        row++;
                    }
                    continue;
                }

                if (grouped && group.Key != null)
                {
                    var banner = ws.Cell(row, 1);
                    banner.Value = string.IsNullOrWhiteSpace(group.Key) ? "(none)" : group.Key;
                    banner.Style.Font.Bold = true;
                    banner.Style.Fill.BackgroundColor = GroupFill;
                    ws.Range(row, 1, row, data.Columns.Count).Merge();
                    row++;
                }

                foreach (var dataRow in group.Rows)
                {
                    rowNumber++;
                    for (int c = 0; c < data.Columns.Count; c++)
                    {
                        var col = data.Columns[c];
                        var raw = ReportLayoutHelper.CellRaw(dataRow, col, rowNumber);
                        var cell = ws.Cell(row, c + 1);
                        WriteValue(cell, raw, col);
                        cell.Style.Alignment.Horizontal = ToXlAlign(col.Align);
                    }
                    row++;
                }

                // Per-group subtotal
                if (hasTotals && grouped)
                {
                    var totals = ReportLayoutHelper.SumColumns(data.Columns, group.Rows);
                    WriteTotalsRow(ws, data, totals, ref row);
                }
            }

            // Grand total for flat (ungrouped) tables
            if (hasTotals && !grouped)
            {
                var totals = ReportLayoutHelper.SumColumns(data.Columns, data.Rows);
                WriteTotalsRow(ws, data, totals, ref row);
            }
        }

        private static void WriteTotalsRow(IXLWorksheet ws, ReportData data, decimal?[] totals, ref int row)
        {
            bool labelPlaced = false;
            for (int c = 0; c < data.Columns.Count; c++)
            {
                var cell = ws.Cell(row, c + 1);
                cell.Style.Font.Bold = true;
                cell.Style.Border.TopBorder = XLBorderStyleValues.Thin;

                if (totals[c].HasValue)
                {
                    cell.Value = totals[c]!.Value;
                    cell.Style.NumberFormat.Format = data.Columns[c].Format ?? "#,##0.00";
                    cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                }
                else if (!labelPlaced && c == 0)
                {
                    cell.Value = "Total";
                    labelPlaced = true;
                }
            }
            row++;
        }

        private static void WriteInvoice(IXLWorksheet ws, ReportData data, ref int row)
        {
            var first = data.Rows.FirstOrDefault();

            // Invoice meta block (label : value)
            if (first != null && data.MetaFields.Count > 0)
            {
                foreach (var field in data.MetaFields)
                {
                    var label = ws.Cell(row, 1);
                    label.Value = field.Label + ":";
                    label.Style.Font.Bold = true;
                    var value = ws.Cell(row, 2);
                    value.Value = ReportLayoutHelper.DisplayField(ReportLayoutHelper.FieldValue(first, field.Field), field);
                    row++;
                }
                row++; // spacer
            }

            // Line-item header
            int headerRow = row;
            for (int c = 0; c < data.Columns.Count; c++)
            {
                var cell = ws.Cell(headerRow, c + 1);
                cell.Value = data.Columns[c].Header;
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = HeaderFill;
                cell.Style.Font.FontColor = XLColor.White;
                cell.Style.Alignment.Horizontal = ToXlAlign(data.Columns[c].Align);
            }
            row++;

            int rowNumber = 0;
            foreach (var dataRow in data.Rows)
            {
                rowNumber++;
                for (int c = 0; c < data.Columns.Count; c++)
                {
                    var col = data.Columns[c];
                    var raw = ReportLayoutHelper.CellRaw(dataRow, col, rowNumber);
                    var cell = ws.Cell(row, c + 1);
                    WriteValue(cell, raw, col);
                    cell.Style.Alignment.Horizontal = ToXlAlign(col.Align);
                    cell.Style.Border.BottomBorder = XLBorderStyleValues.Hair;
                }
                row++;
            }

            // Summary block (right aligned label/value under the last two columns)
            if (first != null && data.SummaryFields.Count > 0)
            {
                row++;
                int labelCol = Math.Max(1, data.Columns.Count - 1);
                int valueCol = Math.Max(2, data.Columns.Count);
                foreach (var field in data.SummaryFields)
                {
                    var label = ws.Cell(row, labelCol);
                    label.Value = field.Label + ":";
                    label.Style.Font.Bold = true;
                    label.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

                    var value = ws.Cell(row, valueCol);
                    WriteValue(value, ReportLayoutHelper.FieldValue(first, field.Field),
                        new ReportColumn(field.Field, field.Label, field.Type, format: field.Format));
                    value.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                    row++;
                }
            }
        }

        private static void WriteValue(IXLCell cell, object? raw, ReportColumn col)
        {
            if (raw is null || raw is DBNull)
            {
                cell.Value = string.Empty;
                return;
            }

            if (ReportValue.IsNumeric(col.Type))
            {
                var num = ReportValue.AsNumber(raw);
                if (num.HasValue)
                {
                    cell.Value = num.Value;
                    cell.Style.NumberFormat.Format = col.Format ?? "#,##0.00";
                    return;
                }
            }
            else if (ReportValue.IsDate(col.Type))
            {
                var date = ReportValue.AsDate(raw);
                if (date.HasValue)
                {
                    cell.Value = date.Value;
                    cell.Style.DateFormat.Format = col.Format ?? "dd-MMM-yyyy";
                    return;
                }
            }

            cell.Value = ReportValue.Display(raw, col);
        }

        private static XLAlignmentHorizontalValues ToXlAlign(ColumnAlign align) => align switch
        {
            ColumnAlign.Right => XLAlignmentHorizontalValues.Right,
            ColumnAlign.Center => XLAlignmentHorizontalValues.Center,
            _ => XLAlignmentHorizontalValues.Left
        };

        private static string BuildParameterText(ReportData data)
        {
            if (data.Parameters.Count == 0) return string.Empty;
            return string.Join("   ", data.Parameters.Select(kv => $"{kv.Key}: {kv.Value}"));
        }
    }
}
