using InventoryAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventoryAPI.Infrastructure.Migrations
{
    /// <summary>
    /// Seeds the static data the application needs to be usable on a fresh database:
    /// reference types, the chart of accounts, a placeholder company for report headers, and
    /// the menu tree. Every block is guarded by <c>IF NOT EXISTS</c>.
    /// <para>
    /// Identity roles and the superadmin user are seeded at startup instead — creating a user
    /// needs <c>UserManager</c> to hash the password, which a migration cannot do.
    /// </para>
    /// </summary>
    public partial class SeedReferenceData : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
            => migrationBuilder.SqlFromResource("ReferenceData.sql");

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM dbo.MenuRoles;");
            migrationBuilder.Sql("DELETE FROM dbo.Menus;");
            migrationBuilder.Sql("DELETE FROM dbo.Company;");
            migrationBuilder.Sql("DELETE FROM dbo.GeneralLedger;");
            migrationBuilder.Sql("DELETE FROM dbo.ReferenceType;");
        }
    }
}
