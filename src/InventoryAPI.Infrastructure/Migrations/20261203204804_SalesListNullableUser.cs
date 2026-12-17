using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventoryAPI.Infrastructure.Migrations
{
    /// <summary>
    /// No database change. <c>SalesDTO.UserID</c> (the <c>sp_GetAllSales</c> result) became
    /// nullable, because sales no longer write <c>Sales.UserID</c> and the NULL broke
    /// <c>GET /api/Sales/sales</c>; this migration only records that in the model snapshot.
    /// </summary>
    public partial class SalesListNullableUser : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
