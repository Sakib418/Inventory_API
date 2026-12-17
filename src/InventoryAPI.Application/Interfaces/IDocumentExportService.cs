using System.Collections.Generic;
using System.Threading.Tasks;
using InventoryAPI.Application.Reports;

namespace InventoryAPI.Application.Interfaces
{
    /// <summary>
    /// Free, in-process report export. Generates Excel/PDF/Word documents without
    /// SSRS (no Windows report server / VM required). The application's only report engine.
    /// </summary>
    public interface IDocumentExportService
    {
        /// <summary>Lists the reports available through the free export path.</summary>
        IReadOnlyList<ReportDescriptor> GetCatalog();

        /// <summary>
        /// Builds the requested report and renders it to the given format.
        /// </summary>
        /// <param name="reportName">Logical report name (see <see cref="GetCatalog"/>).</param>
        /// <param name="parameters">Report parameters (e.g. FromDate/ToDate), matched to the SP by name.</param>
        /// <param name="format">Excel, Pdf or Word.</param>
        Task<ReportFile> GenerateAsync(
            string reportName,
            IDictionary<string, string> parameters,
            ExportFormat format);
    }
}
