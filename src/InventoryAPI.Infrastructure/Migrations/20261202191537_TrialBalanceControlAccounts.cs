using InventoryAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventoryAPI.Infrastructure.Migrations
{
    /// <summary>
    /// The trial balance now includes the customer and supplier legs (as Receivable / Payable
    /// control lines) and shows net balances, so its totals agree; the dashboard's supplier due
    /// uses the right sign. Reporting procedures only; no model or data change.
    /// </summary>
    public partial class TrialBalanceControlAccounts : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.SqlFromResource("usp_GetTrialBalance.sql");
            migrationBuilder.SqlFromResource("sp_Dashboard.sql");
        }

        /// <summary>Intentionally empty; see Persistence/Sql/README.md.</summary>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
