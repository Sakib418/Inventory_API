using System;
using InventoryAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventoryAPI.Infrastructure.Migrations
{
    /// <summary>
    /// "Now" and "today" are the shop's local time (Bangladesh, UTC+06:00) instead of the database
    /// server's clock, which is UTC on Azure SQL: before 06:00 in Dhaka, sales were dated, numbered
    /// and reported as the previous day. Adds dbo.fn_BusinessNow(), re-runs every procedure that
    /// read GETDATE(), and gives the date columns the same time as their default (inline, see
    /// BusinessTimeSql). Rows already saved keep the dates they were given.
    /// </summary>
    public partial class BusinessDate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.SqlFromResource("fn_BusinessNow.sql"); // first: the procedures call it
            migrationBuilder.SqlFromResource("sp_AddCategory.sql");
            migrationBuilder.SqlFromResource("sp_AddCustomer.sql");
            migrationBuilder.SqlFromResource("sp_AddPurchase.sql");
            migrationBuilder.SqlFromResource("sp_AddPurchaseReturnHeader.sql");
            migrationBuilder.SqlFromResource("sp_AddQuotationHeader.sql");
            migrationBuilder.SqlFromResource("sp_AddSales.sql");
            migrationBuilder.SqlFromResource("sp_AddSalesReturnHeader.sql");
            migrationBuilder.SqlFromResource("sp_AddSupplier.sql");
            migrationBuilder.SqlFromResource("sp_Dashboard.sql");
            migrationBuilder.SqlFromResource("sp_UpdateCategory.sql");
            migrationBuilder.SqlFromResource("sp_UpdateProduct.sql");
            migrationBuilder.SqlFromResource("usp_DailyCashInHand.sql");
            migrationBuilder.SqlFromResource("usp_GetAgingReport.sql");
            migrationBuilder.SqlFromResource("usp_GetProfitAndLoss.sql");
            migrationBuilder.SqlFromResource("usp_InsertAccountTransaction_Fix.sql");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ReturnDate",
                table: "SalesReturns",
                type: "datetime",
                nullable: false,
                defaultValueSql: "(CONVERT([datetime],dateadd(minute,(360),sysutcdatetime())))",
                oldClrType: typeof(DateTime),
                oldType: "datetime",
                oldDefaultValueSql: "(getdate())");

            migrationBuilder.AlterColumn<DateTime>(
                name: "SaleDate",
                table: "Sales",
                type: "datetime",
                nullable: false,
                defaultValueSql: "(CONVERT([datetime],dateadd(minute,(360),sysutcdatetime())))",
                oldClrType: typeof(DateTime),
                oldType: "datetime",
                oldDefaultValueSql: "(getdate())");

            migrationBuilder.AlterColumn<DateTime>(
                name: "QuotationDate",
                table: "QuotationHeader",
                type: "datetime",
                nullable: false,
                defaultValueSql: "(CONVERT([datetime],dateadd(minute,(360),sysutcdatetime())))",
                oldClrType: typeof(DateTime),
                oldType: "datetime",
                oldDefaultValueSql: "(getdate())");

            migrationBuilder.AlterColumn<DateTime>(
                name: "PurchaseDate",
                table: "Purchases",
                type: "datetime",
                nullable: false,
                defaultValueSql: "(CONVERT([datetime],dateadd(minute,(360),sysutcdatetime())))",
                oldClrType: typeof(DateTime),
                oldType: "datetime",
                oldDefaultValueSql: "(getdate())");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ReturnDate",
                table: "PurchaseReturns",
                type: "datetime",
                nullable: false,
                defaultValueSql: "(CONVERT([datetime],dateadd(minute,(360),sysutcdatetime())))",
                oldClrType: typeof(DateTime),
                oldType: "datetime",
                oldDefaultValueSql: "(getdate())");

            migrationBuilder.AlterColumn<DateTime>(
                name: "EnteredOn",
                table: "Products",
                type: "datetime",
                nullable: true,
                defaultValueSql: "(CONVERT([datetime],dateadd(minute,(360),sysutcdatetime())))",
                oldClrType: typeof(DateTime),
                oldType: "datetime",
                oldNullable: true,
                oldDefaultValueSql: "(getdate())");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                table: "Menus",
                type: "datetime",
                nullable: true,
                defaultValueSql: "(CONVERT([datetime],dateadd(minute,(360),sysutcdatetime())))",
                oldClrType: typeof(DateTime),
                oldType: "datetime",
                oldNullable: true,
                oldDefaultValueSql: "(getdate())");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                table: "Menus",
                type: "datetime",
                nullable: true,
                defaultValueSql: "(CONVERT([datetime],dateadd(minute,(360),sysutcdatetime())))",
                oldClrType: typeof(DateTime),
                oldType: "datetime",
                oldNullable: true,
                oldDefaultValueSql: "(getdate())");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ActionDate",
                table: "CategoryHistory",
                type: "datetime",
                nullable: true,
                defaultValueSql: "(CONVERT([datetime],dateadd(minute,(360),sysutcdatetime())))",
                oldClrType: typeof(DateTime),
                oldType: "datetime",
                oldNullable: true,
                oldDefaultValueSql: "(getdate())");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedDate",
                table: "AccountTransactions",
                type: "datetime",
                nullable: false,
                defaultValueSql: "(CONVERT([datetime],dateadd(minute,(360),sysutcdatetime())))",
                oldClrType: typeof(DateTime),
                oldType: "datetime",
                oldDefaultValueSql: "(getdate())");
        }

        // Down restores the getdate() defaults only. The procedures keep calling fn_BusinessNow
        // (the previous bodies are not recoverable from resources), so the function stays too.
        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<DateTime>(
                name: "ReturnDate",
                table: "SalesReturns",
                type: "datetime",
                nullable: false,
                defaultValueSql: "(getdate())",
                oldClrType: typeof(DateTime),
                oldType: "datetime",
                oldDefaultValueSql: "(CONVERT([datetime],dateadd(minute,(360),sysutcdatetime())))");

            migrationBuilder.AlterColumn<DateTime>(
                name: "SaleDate",
                table: "Sales",
                type: "datetime",
                nullable: false,
                defaultValueSql: "(getdate())",
                oldClrType: typeof(DateTime),
                oldType: "datetime",
                oldDefaultValueSql: "(CONVERT([datetime],dateadd(minute,(360),sysutcdatetime())))");

            migrationBuilder.AlterColumn<DateTime>(
                name: "QuotationDate",
                table: "QuotationHeader",
                type: "datetime",
                nullable: false,
                defaultValueSql: "(getdate())",
                oldClrType: typeof(DateTime),
                oldType: "datetime",
                oldDefaultValueSql: "(CONVERT([datetime],dateadd(minute,(360),sysutcdatetime())))");

            migrationBuilder.AlterColumn<DateTime>(
                name: "PurchaseDate",
                table: "Purchases",
                type: "datetime",
                nullable: false,
                defaultValueSql: "(getdate())",
                oldClrType: typeof(DateTime),
                oldType: "datetime",
                oldDefaultValueSql: "(CONVERT([datetime],dateadd(minute,(360),sysutcdatetime())))");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ReturnDate",
                table: "PurchaseReturns",
                type: "datetime",
                nullable: false,
                defaultValueSql: "(getdate())",
                oldClrType: typeof(DateTime),
                oldType: "datetime",
                oldDefaultValueSql: "(CONVERT([datetime],dateadd(minute,(360),sysutcdatetime())))");

            migrationBuilder.AlterColumn<DateTime>(
                name: "EnteredOn",
                table: "Products",
                type: "datetime",
                nullable: true,
                defaultValueSql: "(getdate())",
                oldClrType: typeof(DateTime),
                oldType: "datetime",
                oldNullable: true,
                oldDefaultValueSql: "(CONVERT([datetime],dateadd(minute,(360),sysutcdatetime())))");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                table: "Menus",
                type: "datetime",
                nullable: true,
                defaultValueSql: "(getdate())",
                oldClrType: typeof(DateTime),
                oldType: "datetime",
                oldNullable: true,
                oldDefaultValueSql: "(CONVERT([datetime],dateadd(minute,(360),sysutcdatetime())))");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                table: "Menus",
                type: "datetime",
                nullable: true,
                defaultValueSql: "(getdate())",
                oldClrType: typeof(DateTime),
                oldType: "datetime",
                oldNullable: true,
                oldDefaultValueSql: "(CONVERT([datetime],dateadd(minute,(360),sysutcdatetime())))");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ActionDate",
                table: "CategoryHistory",
                type: "datetime",
                nullable: true,
                defaultValueSql: "(getdate())",
                oldClrType: typeof(DateTime),
                oldType: "datetime",
                oldNullable: true,
                oldDefaultValueSql: "(CONVERT([datetime],dateadd(minute,(360),sysutcdatetime())))");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedDate",
                table: "AccountTransactions",
                type: "datetime",
                nullable: false,
                defaultValueSql: "(getdate())",
                oldClrType: typeof(DateTime),
                oldType: "datetime",
                oldDefaultValueSql: "(CONVERT([datetime],dateadd(minute,(360),sysutcdatetime())))");
        }
    }
}
