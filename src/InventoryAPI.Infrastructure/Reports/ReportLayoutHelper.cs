using System.Collections.Generic;
using System.Globalization;
using InventoryAPI.Application.Reports;

namespace InventoryAPI.Infrastructure.Reports
{
    /// <summary>A contiguous block of rows sharing the same group key.</summary>
    internal sealed class ReportGroup
    {
        public string? Key { get; set; }

        /// <summary>A result line (see <see cref="ReportData.SummaryGroups"/>): no banner, no subtotal, bold.</summary>
        public bool IsSummary { get; set; }

        public List<Dictionary<string, object?>> Rows { get; } = new();
    }

    /// <summary>Grouping, totalling and cell-value helpers shared by every renderer.</summary>
    internal static class ReportLayoutHelper
    {
        /// <summary>
        /// Splits rows into groups by <see cref="ReportData.GroupByField"/>, preserving the
        /// order the rows arrive in (the report SPs already ORDER BY the group field).
        /// When no group field is set, returns a single group with a null key.
        /// </summary>
        public static List<ReportGroup> GroupRows(ReportData data)
        {
            var groups = new List<ReportGroup>();

            if (string.IsNullOrEmpty(data.GroupByField))
            {
                var single = new ReportGroup { Key = null };
                single.Rows.AddRange(data.Rows);
                groups.Add(single);
                return groups;
            }

            ReportGroup? current = null;
            foreach (var row in data.Rows)
            {
                row.TryGetValue(data.GroupByField!, out var raw);
                var key = raw is null ? string.Empty : System.Convert.ToString(raw, CultureInfo.InvariantCulture) ?? string.Empty;

                if (current == null || current.Key != key)
                {
                    current = new ReportGroup { Key = key, IsSummary = data.SummaryGroups.Contains(key) };
                    groups.Add(current);
                }
                current.Rows.Add(row);
            }
            return groups;
        }

        /// <summary>Returns per-column sums for columns flagged <see cref="ReportColumn.Total"/>.</summary>
        public static decimal?[] SumColumns(IReadOnlyList<ReportColumn> columns, IEnumerable<Dictionary<string, object?>> rows)
        {
            var totals = new decimal?[columns.Count];
            foreach (var row in rows)
            {
                for (int c = 0; c < columns.Count; c++)
                {
                    if (!columns[c].Total) continue;
                    row.TryGetValue(columns[c].Field, out var raw);
                    var num = ReportValue.AsNumber(raw);
                    if (num.HasValue) totals[c] = (totals[c] ?? 0) + num.Value;
                }
            }
            return totals;
        }

        public static bool HasAnyTotal(IReadOnlyList<ReportColumn> columns)
        {
            foreach (var col in columns)
                if (col.Total) return true;
            return false;
        }

        /// <summary>
        /// Returns the raw value for a cell, resolving the row-number sentinel column.
        /// </summary>
        public static object? CellRaw(Dictionary<string, object?> row, ReportColumn column, int oneBasedRowNumber)
        {
            if (column.Field == ReportColumn.RowNumberField)
                return oneBasedRowNumber;
            row.TryGetValue(column.Field, out var raw);
            return raw;
        }

        public static object? FieldValue(Dictionary<string, object?> row, string field)
        {
            row.TryGetValue(field, out var raw);
            return raw;
        }

        /// <summary>Formats a <see cref="ReportField"/> value (invoice meta/summary lines).</summary>
        public static string DisplayField(object? value, ReportField field)
        {
            var column = new ReportColumn(field.Field, field.Label, field.Type, format: field.Format);
            return ReportValue.Display(value, column);
        }
    }
}
