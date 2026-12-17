using InventoryAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventoryAPI.Infrastructure.Migrations
{
    /// <summary>
    /// Two sidebar links pointed at pages that do not exist; payments must go through a cash, bank
    /// or mobile-banking ledger and record how they moved. No model change.
    /// </summary>
    public partial class QuickFixes : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The report pages live under /dashboard/report/; these two links 404ed.
            migrationBuilder.Sql("""
                UPDATE dbo.Menus SET Url = '/dashboard/report/purchases-history' WHERE Url = '/dashboard/purchases-history';
                UPDATE dbo.Menus SET Url = '/dashboard/report/sales-report'      WHERE Url = '/dashboard/sales-report';
                """);

            migrationBuilder.SqlFromResource("sp_AddSales.sql");
            migrationBuilder.SqlFromResource("sp_AddPurchase.sql");
        }

        /// <summary>Intentionally empty: the old links were broken; see Persistence/Sql/README.md.</summary>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
