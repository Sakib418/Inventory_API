using InventoryAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventoryAPI.Infrastructure.Migrations
{
    /// <summary>
    /// Deleting a sale, purchase or purchase return reverses the ledger vouchers it posted.
    /// DocumentVouchers links each voucher to its document (the posting procedures now record it);
    /// usp_ReverseDocument posts contra vouchers on the original dates. Existing vouchers are linked
    /// by their description, matched exactly against the texts the posting procedures write.
    /// </summary>
    public partial class DocumentVoucherReversal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DocumentVouchers",
                columns: table => new
                {
                    VoucherNo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    SourceType = table.Column<string>(type: "varchar(20)", nullable: false),
                    SourceID = table.Column<int>(type: "int", nullable: false),
                    ReversalVoucherNo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentVouchers", x => x.VoucherNo);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DocumentVouchers_SourceType_SourceID",
                table: "DocumentVouchers",
                columns: new[] { "SourceType", "SourceID" });

            migrationBuilder.SqlFromResource("usp_InsertAccountTransaction_Fix.sql"); // returns the voucher number
            migrationBuilder.SqlFromResource("sp_AddSales.sql");
            migrationBuilder.SqlFromResource("sp_AddPurchase.sql");
            migrationBuilder.SqlFromResource("sp_AddPurchaseReturnHeader.sql");
            migrationBuilder.SqlFromResource("sp_AddSalesReturnHeader.sql");
            migrationBuilder.SqlFromResource("usp_ReverseDocument.sql");
            migrationBuilder.SqlFromResource("usp_GetAgingReport.sql");

            // Link vouchers posted before this migration (see the file for the matching rules).
            migrationBuilder.SqlFromResource("BackfillDocumentVouchers.sql");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DocumentVouchers");
        }
    }
}
