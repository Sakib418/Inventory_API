using InventoryAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventoryAPI.Infrastructure.Migrations
{
    /// <summary>
    /// sp_AddBrand stamped CreatedAt with GETUTCDATE(), which the BusinessDate migration's search
    /// for GETDATE() missed: brands created before 06:00 in Dhaka were dated the previous day.
    /// No model change.
    /// </summary>
    public partial class BrandCreatedAtShopTime : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
            => migrationBuilder.SqlFromResource("sp_AddBrand.sql");

        protected override void Down(MigrationBuilder migrationBuilder) { }
    }
}
