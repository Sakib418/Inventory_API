using InventoryAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventoryAPI.Infrastructure.Migrations
{
    /// <summary>
    /// Quotation numbers come from usp_NextDocumentNumber (series 'Q') inside the header procedure,
    /// instead of "latest + 1" read in C#. QuotationNo becomes unique where the existing data allows
    /// it. No model change: the index lives in raw SQL, like the conditional stock CHECKs.
    /// </summary>
    public partial class QuotationNumbering : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.SqlFromResource("usp_NextDocumentNumber.sql");
            migrationBuilder.SqlFromResource("sp_AddQuotationHeader.sql");

            // Quotations saved concurrently by the old code may already share a number. Creating
            // the index would then fail the whole migration, so it is added only when there are
            // none; otherwise renumber the duplicates and run this CREATE by hand.
            migrationBuilder.Sql("""
                IF NOT EXISTS (SELECT 1 FROM sys.indexes
                               WHERE name = 'UX_QuotationHeader_QuotationNo' AND object_id = OBJECT_ID('dbo.QuotationHeader'))
                   AND NOT EXISTS (SELECT 1 FROM dbo.QuotationHeader GROUP BY QuotationNo HAVING COUNT(*) > 1)
                    EXEC('CREATE UNIQUE INDEX UX_QuotationHeader_QuotationNo ON dbo.QuotationHeader (QuotationNo);');
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
            => migrationBuilder.Sql("DROP INDEX IF EXISTS UX_QuotationHeader_QuotationNo ON dbo.QuotationHeader;");
    }
}
