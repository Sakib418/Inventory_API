using InventoryAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventoryAPI.Infrastructure.Migrations
{
    /// <summary>
    /// Re-applies the posting procedures with stock guards, plus the new batch-availability
    /// function they share:
    /// <list type="bullet">
    /// <item>sales refuse to take more than is on hand or left in a batch;</item>
    /// <item>sales returns are limited to what the invoice line and batch supplied, and credit the batch back;</item>
    /// <item>purchase returns are limited to what the batch still holds, and post to GL 17 (18 did not exist);</item>
    /// <item>posting procedures run with XACT_ABORT and no longer swallow errors, so the
    /// service-level transaction rolls a failed posting back completely.</item>
    /// </list>
    /// The model is unchanged; only programmable objects move. See <c>Persistence/Sql/README.md</c>.
    /// </summary>
    public partial class StockGuardsAndAtomicPosting : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Function first: the procedures below read it.
            migrationBuilder.SqlFromResource("fn_GetBatchAvailability.sql");

            migrationBuilder.SqlFromResource("sp_AddSales.sql");
            migrationBuilder.SqlFromResource("sp_AddSalesItem.sql");
            migrationBuilder.SqlFromResource("SaveSalesWiseGRNDetail.sql");
            migrationBuilder.SqlFromResource("sp_AddSalesReturnHeader.sql");
            migrationBuilder.SqlFromResource("sp_AddSalesReturnDetail.sql");
            migrationBuilder.SqlFromResource("sp_AddPurchase.sql");
            migrationBuilder.SqlFromResource("sp_AddPurchaseItem.sql");
            migrationBuilder.SqlFromResource("sp_AddPurchaseReturnHeader.sql");
            migrationBuilder.SqlFromResource("sp_AddPurchaseReturnDetail.sql");
            migrationBuilder.SqlFromResource("sp_GetPurchaseByItemID.sql");
            migrationBuilder.SqlFromResource("sp_GetSalesDetailByInvoiceID.sql");
        }

        /// <summary>
        /// Intentionally empty. The previous procedure bodies are not kept anywhere to restore
        /// (resources always hold the current version; see the README's trade-off note), and
        /// dropping the function alone would break the procedures that still call it. To go back,
        /// revert the commit and re-apply the procedures from the older files.
        /// </summary>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
