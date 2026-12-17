using InventoryAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventoryAPI.Infrastructure.Migrations
{
    /// <summary>
    /// Creates every stored procedure and function from the embedded scripts under
    /// <c>Persistence/Sql</c>. Each script is <c>CREATE OR ALTER</c>, so re-applying this
    /// migration simply refreshes the objects from source control.
    /// See <c>Persistence/Sql/README.md</c>.
    /// </summary>
    public partial class ProgrammableObjects : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
            => migrationBuilder.ApplyAllProgrammableObjects();

        protected override void Down(MigrationBuilder migrationBuilder)
            => migrationBuilder.DropAllProgrammableObjects();
    }
}
