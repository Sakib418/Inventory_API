using InventoryAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventoryAPI.Infrastructure.Migrations
{
    /// <summary>
    /// SaleDetails.LineTotal becomes net of the line's ItemDiscount percentage (it ignored it), and
    /// the return-detail procedures refuse refund/return prices above what was paid. Header totals
    /// are now derived from the lines in the services (DocumentTotals).
    /// </summary>
    public partial class ServerSideTotals : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<decimal>(
                name: "LineTotal",
                table: "SaleDetails",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                computedColumnSql: "(CONVERT([decimal](18,2),([Quantity]*[UnitPrice])*((100)-isnull([ItemDiscount],(0)))/(100)))",
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldComputedColumnSql: "([Quantity]*[UnitPrice])");

            migrationBuilder.SqlFromResource("sp_AddSalesReturnDetail.sql");
            migrationBuilder.SqlFromResource("sp_AddPurchaseReturnDetail.sql");
            migrationBuilder.SqlFromResource("sp_GetSalesDetailByInvoiceID.sql");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<decimal>(
                name: "LineTotal",
                table: "SaleDetails",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                computedColumnSql: "([Quantity]*[UnitPrice])",
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldComputedColumnSql: "(CONVERT([decimal](18,2),([Quantity]*[UnitPrice])*((100)-isnull([ItemDiscount],(0)))/(100)))");
        }
    }
}
