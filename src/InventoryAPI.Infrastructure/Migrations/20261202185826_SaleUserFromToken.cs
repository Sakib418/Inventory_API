using InventoryAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventoryAPI.Infrastructure.Migrations
{
    /// <summary>
    /// Sale ledger rows record the authenticated user (passed in as @PostedBy) instead of the
    /// client-supplied UserID, which the API no longer accepts. No model change.
    /// </summary>
    public partial class SaleUserFromToken : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
            => migrationBuilder.SqlFromResource("sp_AddSales.sql");

        /// <summary>Intentionally empty; see Persistence/Sql/README.md.</summary>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
