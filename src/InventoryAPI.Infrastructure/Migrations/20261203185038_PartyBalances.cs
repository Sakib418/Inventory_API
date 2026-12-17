using InventoryAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventoryAPI.Infrastructure.Migrations
{
    /// <summary>
    /// Customer and supplier lists keep the opening balance when a party has no ledger rows, and
    /// supplier balances are signed Cr - Dr (what we owe). No model change.
    /// </summary>
    public partial class PartyBalances : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.SqlFromResource("sp_GetAllCustomers.sql");
            migrationBuilder.SqlFromResource("sp_GetAllSuppliers.sql");
        }

        // The previous definitions were wrong; there is nothing worth restoring.
        protected override void Down(MigrationBuilder migrationBuilder) { }
    }
}
