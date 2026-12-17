using InventoryAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventoryAPI.Infrastructure.Migrations
{
    /// <summary>
    /// Profit and loss with cost of goods sold, aging that applies payments to the oldest debts
    /// first, and dashboard monthly figures limited to the current year. Reporting procedures only.
    /// </summary>
    public partial class ReportCorrectness : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.SqlFromResource("usp_GetProfitAndLoss.sql");
            migrationBuilder.SqlFromResource("usp_GetAgingReport.sql");
            migrationBuilder.SqlFromResource("sp_Dashboard.sql");
        }

        /// <summary>Intentionally empty; see Persistence/Sql/README.md.</summary>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
