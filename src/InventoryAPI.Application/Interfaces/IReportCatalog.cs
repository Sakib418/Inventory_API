using System.Collections.Generic;
using InventoryAPI.Application.Reports;

namespace InventoryAPI.Application.Interfaces
{
    /// <summary>
    /// Registry of hand-crafted report definitions for the free export path.
    /// Add a report by registering a <see cref="ReportDefinition"/> here.
    /// </summary>
    public interface IReportCatalog
    {
        IReadOnlyList<ReportDefinition> All();

        /// <summary>Returns the definition for the given name, or null if not registered.</summary>
        ReportDefinition? Find(string name);
    }
}
