using InventoryAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventoryAPI.Infrastructure.Migrations
{
    /// <summary>
    /// Replaces every MAX()+1 number generator (sales, purchases, both returns, ledger vouchers)
    /// with <c>usp_NextDocumentNumber</c> over a counter table, so concurrent postings no longer
    /// collide on the unique invoice indexes or share a voucher number. Counters seed themselves
    /// from the numbers already issued, so existing data needs no backfill.
    /// </summary>
    public partial class DocumentNumberCounters : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DocumentNumberCounters",
                columns: table => new
                {
                    Series = table.Column<string>(type: "varchar(4)", nullable: false),
                    Period = table.Column<string>(type: "varchar(8)", nullable: false),
                    LastNumber = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentNumberCounters", x => new { x.Series, x.Period });
                });

            migrationBuilder.SqlFromResource("usp_NextDocumentNumber.sql");
            migrationBuilder.SqlFromResource("sp_AddSales.sql");
            migrationBuilder.SqlFromResource("sp_AddPurchase.sql");
            migrationBuilder.SqlFromResource("sp_AddSalesReturnHeader.sql");
            migrationBuilder.SqlFromResource("sp_AddPurchaseReturnHeader.sql");
            migrationBuilder.SqlFromResource("usp_InsertAccountTransaction_Fix.sql");

            // No caller left (sp_AddPurchase used it); the source moved to Sql/Unused.
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS [dbo].[fn_GenerateInvoiceNo];");
        }

        /// <summary>
        /// Drops the table and the allocator. The posting procedures keep their current bodies
        /// (resources always hold the latest version), so revert the commit and re-apply the
        /// procedures before running the app against a database rolled back this far.
        /// </summary>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS [dbo].[usp_NextDocumentNumber];");
            migrationBuilder.DropTable(
                name: "DocumentNumberCounters");
        }
    }
}
