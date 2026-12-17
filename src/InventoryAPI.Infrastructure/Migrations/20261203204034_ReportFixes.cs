using InventoryAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventoryAPI.Infrastructure.Migrations
{
    /// <summary>
    /// Report procedures: sales details attribute returns to their own line (and no longer
    /// repeat a line per batch); both details reports include the whole last day; the invoice's
    /// "Total Outstanding" counts only what was posted before it; stock movement uses batch
    /// availability and the product's reorder status; the trial balance total is labelled "Total".
    /// No model change.
    /// </summary>
    public partial class ReportFixes : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.SqlFromResource("usp_GetSalesDetailsReport.sql");
            migrationBuilder.SqlFromResource("usp_GetPurchaseDetailsReport.sql");
            migrationBuilder.SqlFromResource("usp_GetInvoiceReport.sql");
            migrationBuilder.SqlFromResource("usp_GetStockDetailsReport.sql");
            migrationBuilder.SqlFromResource("usp_GetTrialBalance.sql");
        }

        protected override void Down(MigrationBuilder migrationBuilder) { }
    }
}
