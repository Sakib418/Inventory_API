using InventoryAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventoryAPI.Infrastructure.Migrations
{
    /// <summary>
    /// Reports are generated in-process only (no SSRS): the invoice report can be looked up by
    /// SaleID, and a quotation report procedure is added. No model change.
    /// </summary>
    public partial class LocalReports : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.SqlFromResource("usp_GetInvoiceReport.sql");
            migrationBuilder.SqlFromResource("usp_GetQuotationReport.sql");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
            => migrationBuilder.Sql("DROP PROCEDURE IF EXISTS [dbo].[usp_GetQuotationReport];");
    }
}
