using System;
using System.Globalization;
using InventoryAPI.Application.Reports;

namespace InventoryAPI.Infrastructure.Reports
{
    /// <summary>Shared value coercion/formatting used by all renderers.</summary>
    internal static class ReportValue
    {
        public static bool IsNumeric(ReportColumnType type)
            => type is ReportColumnType.Integer or ReportColumnType.Decimal;

        public static bool IsDate(ReportColumnType type)
            => type is ReportColumnType.Date or ReportColumnType.DateTime;

        /// <summary>Returns the value as a decimal for totalling, or null if not numeric.</summary>
        public static decimal? AsNumber(object? value)
        {
            if (value is null || value is DBNull) return null;
            try
            {
                return Convert.ToDecimal(value, CultureInfo.InvariantCulture);
            }
            catch
            {
                return null;
            }
        }

        public static DateTime? AsDate(object? value)
        {
            if (value is null || value is DBNull) return null;
            if (value is DateTime dt) return dt;
            return DateTime.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture),
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
                ? parsed
                : (DateTime?)null;
        }

        /// <summary>Formats a value to its display string per the column definition.</summary>
        public static string Display(object? value, ReportColumn column)
        {
            if (value is null || value is DBNull) return string.Empty;

            if (IsNumeric(column.Type))
            {
                var num = AsNumber(value);
                return num.HasValue
                    ? num.Value.ToString(column.Format ?? "0", CultureInfo.InvariantCulture)
                    : Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
            }

            if (IsDate(column.Type))
            {
                var date = AsDate(value);
                return date.HasValue
                    ? date.Value.ToString(column.Format ?? "dd-MMM-yyyy", CultureInfo.InvariantCulture)
                    : string.Empty;
            }

            return Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
        }
    }
}
