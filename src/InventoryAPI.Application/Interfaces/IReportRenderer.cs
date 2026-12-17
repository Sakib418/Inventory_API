using InventoryAPI.Application.Reports;

namespace InventoryAPI.Application.Interfaces
{
    /// <summary>
    /// Renders resolved <see cref="ReportData"/> into a specific document format.
    /// One implementation per <see cref="ExportFormat"/> (Excel/PDF/Word).
    /// </summary>
    public interface IReportRenderer
    {
        ExportFormat Format { get; }

        /// <summary>File extension (without dot), e.g. "xlsx".</summary>
        string FileExtension { get; }

        /// <summary>MIME type for the produced document.</summary>
        string ContentType { get; }

        byte[] Render(ReportData data);
    }
}
