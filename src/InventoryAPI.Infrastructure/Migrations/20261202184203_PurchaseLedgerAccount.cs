using InventoryAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventoryAPI.Infrastructure.Migrations
{
    /// <summary>
    /// Purchases now debit GL 16 "Purchase" (they debited GL 17 "Purchase Return"), post the paid
    /// amount as a Payment from the ledger the request names, and record the real user instead of
    /// a hard-coded 1. Also corrects every purchase already posted to GL 17.
    /// </summary>
    public partial class PurchaseLedgerAccount : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.SqlFromResource("sp_AddPurchase.sql");

            // Correct history: every purchase so far debited GL 17 "Purchase Return" instead of
            // GL 16 "Purchase". Only TransType 'Purchase' rows move; purchase returns (TransType
            // 'Return'), which rightly use GL 17, are untouched. Both columns carry the GL id.
            migrationBuilder.Sql("""
                UPDATE dbo.AccountTransactions
                SET RefID = 16, PaymentLedger = 16
                WHERE TransType = 'Purchase' AND RefType = 'GL' AND PaymentLedger = 17;
                """);
        }

        /// <summary>
        /// Intentionally empty. The GL correction is not reversed (moving purchases back into
        /// "Purchase Return" would re-introduce the error), and the procedure keeps its current
        /// body; see Persistence/Sql/README.md.
        /// </summary>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
