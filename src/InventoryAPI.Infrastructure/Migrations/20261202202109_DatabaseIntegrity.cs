using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventoryAPI.Infrastructure.Migrations
{
    /// <summary>
    /// Integrity the original schema lacked: foreign keys from sale, return and allocation lines to
    /// their products, batches and original lines; ledger indexes; NOT NULL stock columns; and,
    /// where the data allows, CHECK constraints against negative stock. Written to apply safely to a
    /// production database whose existing rows may not meet these rules.
    /// </summary>
    public partial class DatabaseIntegrity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "GRNID",
                table: "SalesReturnDetails",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int",
                oldDefaultValueSql: "((0))");

            migrationBuilder.AlterColumn<decimal>(
                name: "BalanceQty",
                table: "PurchaseDetails",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValueSql: "((0))",
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "SIH",
                table: "Products",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValueSql: "((0))",
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldNullable: true,
                oldDefaultValueSql: "((0))");

            migrationBuilder.CreateIndex(
                name: "IX_SalesWiseGRNDetails_ProductID",
                table: "SalesWiseGRNDetails",
                column: "ProductID");

            migrationBuilder.CreateIndex(
                name: "IX_SalesWiseGRNDetails_PurchaseID",
                table: "SalesWiseGRNDetails",
                column: "PurchaseID");

            migrationBuilder.CreateIndex(
                name: "IX_SalesReturnDetails_GRNID",
                table: "SalesReturnDetails",
                column: "GRNID");

            migrationBuilder.CreateIndex(
                name: "IX_SalesReturnDetails_ProductID",
                table: "SalesReturnDetails",
                column: "ProductID");

            migrationBuilder.CreateIndex(
                name: "IX_SalesReturnDetails_PurchaseID",
                table: "SalesReturnDetails",
                column: "PurchaseID");

            migrationBuilder.CreateIndex(
                name: "IX_SalesReturnDetails_SalesDetailID",
                table: "SalesReturnDetails",
                column: "SalesDetailID");

            migrationBuilder.CreateIndex(
                name: "IX_SaleDetails_ProductID",
                table: "SaleDetails",
                column: "ProductID");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseReturnDetails_ProductID",
                table: "PurchaseReturnDetails",
                column: "ProductID");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseReturnDetails_PurchaseDetailID",
                table: "PurchaseReturnDetails",
                column: "PurchaseDetailID");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseReturnDetails_PurchaseID",
                table: "PurchaseReturnDetails",
                column: "PurchaseID");

            migrationBuilder.CreateIndex(
                name: "IX_AccountTransactions_RefType_RefID_TransDate",
                table: "AccountTransactions",
                columns: new[] { "RefType", "RefID", "TransDate" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountTransactions_VoucherNo",
                table: "AccountTransactions",
                column: "VoucherNo");

            // References that point nowhere (the old purchase-return procedure stored
            // PurchaseDetailID = 0, a return with no batch stored GRNID = 0) are cleared before the
            // foreign keys go on. These columns are all nullable; NULL means "not known".
            migrationBuilder.Sql("""
                UPDATE r SET PurchaseDetailID = NULL FROM dbo.PurchaseReturnDetails r
                 WHERE r.PurchaseDetailID IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.PurchaseDetails d WHERE d.PurchaseDetailID = r.PurchaseDetailID);
                UPDATE r SET PurchaseID = NULL FROM dbo.PurchaseReturnDetails r
                 WHERE r.PurchaseID IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Purchases p WHERE p.PurchaseID = r.PurchaseID);
                UPDATE r SET SalesDetailID = NULL FROM dbo.SalesReturnDetails r
                 WHERE r.SalesDetailID IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.SaleDetails d WHERE d.SaleDetailID = r.SalesDetailID);
                UPDATE r SET GRNID = NULL FROM dbo.SalesReturnDetails r
                 WHERE r.GRNID IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Purchases p WHERE p.PurchaseID = r.GRNID);
                UPDATE r SET PurchaseID = NULL FROM dbo.SalesReturnDetails r
                 WHERE r.PurchaseID IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Purchases p WHERE p.PurchaseID = r.PurchaseID);
                """);

            // Foreign keys, added so existing orphans cannot fail the deploy (see the helper below).
            AddForeignKeyTolerantOfOrphans(migrationBuilder, "FK_PurchaseReturnDetails_Products_ProductID", "PurchaseReturnDetails", "ProductID", "Products", "ProductID");
            AddForeignKeyTolerantOfOrphans(migrationBuilder, "FK_PurchaseReturnDetails_PurchaseDetails_PurchaseDetailID", "PurchaseReturnDetails", "PurchaseDetailID", "PurchaseDetails", "PurchaseDetailID");
            AddForeignKeyTolerantOfOrphans(migrationBuilder, "FK_PurchaseReturnDetails_Purchases_PurchaseID", "PurchaseReturnDetails", "PurchaseID", "Purchases", "PurchaseID");
            AddForeignKeyTolerantOfOrphans(migrationBuilder, "FK_SaleDetails_Products_ProductID", "SaleDetails", "ProductID", "Products", "ProductID");
            AddForeignKeyTolerantOfOrphans(migrationBuilder, "FK_SalesReturnDetails_Products_ProductID", "SalesReturnDetails", "ProductID", "Products", "ProductID");
            AddForeignKeyTolerantOfOrphans(migrationBuilder, "FK_SalesReturnDetails_Purchases_GRNID", "SalesReturnDetails", "GRNID", "Purchases", "PurchaseID");
            AddForeignKeyTolerantOfOrphans(migrationBuilder, "FK_SalesReturnDetails_Purchases_PurchaseID", "SalesReturnDetails", "PurchaseID", "Purchases", "PurchaseID");
            AddForeignKeyTolerantOfOrphans(migrationBuilder, "FK_SalesReturnDetails_SaleDetails_SalesDetailID", "SalesReturnDetails", "SalesDetailID", "SaleDetails", "SaleDetailID");
            AddForeignKeyTolerantOfOrphans(migrationBuilder, "FK_SalesWiseGRNDetails_Products_ProductID", "SalesWiseGRNDetails", "ProductID", "Products", "ProductID");
            AddForeignKeyTolerantOfOrphans(migrationBuilder, "FK_SalesWiseGRNDetails_Purchases_PurchaseID", "SalesWiseGRNDetails", "PurchaseID", "Purchases", "PurchaseID");

            // Stock can never be negative, but production may already hold negative rows (from
            // before the stock guards), and a CHECK there would then block even *receiving* stock
            // into an oversold product. So each constraint is added only when no row violates it;
            // otherwise it is skipped and can be added once the data is corrected (same SQL).
            migrationBuilder.Sql("""
                IF NOT EXISTS (SELECT 1 FROM dbo.Products WHERE SIH < 0)
                    ALTER TABLE dbo.Products ADD CONSTRAINT CK_Products_SIH_NonNegative CHECK (SIH >= 0);
                IF NOT EXISTS (SELECT 1 FROM dbo.PurchaseDetails WHERE BalanceQty < 0)
                    ALTER TABLE dbo.PurchaseDetails ADD CONSTRAINT CK_PurchaseDetails_BalanceQty_NonNegative CHECK (BalanceQty >= 0);
                """);









        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE dbo.Products DROP CONSTRAINT IF EXISTS CK_Products_SIH_NonNegative;
                ALTER TABLE dbo.PurchaseDetails DROP CONSTRAINT IF EXISTS CK_PurchaseDetails_BalanceQty_NonNegative;
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_PurchaseReturnDetails_Products_ProductID",
                table: "PurchaseReturnDetails");

            migrationBuilder.DropForeignKey(
                name: "FK_PurchaseReturnDetails_PurchaseDetails_PurchaseDetailID",
                table: "PurchaseReturnDetails");

            migrationBuilder.DropForeignKey(
                name: "FK_PurchaseReturnDetails_Purchases_PurchaseID",
                table: "PurchaseReturnDetails");

            migrationBuilder.DropForeignKey(
                name: "FK_SaleDetails_Products_ProductID",
                table: "SaleDetails");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesReturnDetails_Products_ProductID",
                table: "SalesReturnDetails");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesReturnDetails_Purchases_GRNID",
                table: "SalesReturnDetails");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesReturnDetails_Purchases_PurchaseID",
                table: "SalesReturnDetails");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesReturnDetails_SaleDetails_SalesDetailID",
                table: "SalesReturnDetails");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesWiseGRNDetails_Products_ProductID",
                table: "SalesWiseGRNDetails");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesWiseGRNDetails_Purchases_PurchaseID",
                table: "SalesWiseGRNDetails");

            migrationBuilder.DropIndex(
                name: "IX_SalesWiseGRNDetails_ProductID",
                table: "SalesWiseGRNDetails");

            migrationBuilder.DropIndex(
                name: "IX_SalesWiseGRNDetails_PurchaseID",
                table: "SalesWiseGRNDetails");

            migrationBuilder.DropIndex(
                name: "IX_SalesReturnDetails_GRNID",
                table: "SalesReturnDetails");

            migrationBuilder.DropIndex(
                name: "IX_SalesReturnDetails_ProductID",
                table: "SalesReturnDetails");

            migrationBuilder.DropIndex(
                name: "IX_SalesReturnDetails_PurchaseID",
                table: "SalesReturnDetails");

            migrationBuilder.DropIndex(
                name: "IX_SalesReturnDetails_SalesDetailID",
                table: "SalesReturnDetails");

            migrationBuilder.DropIndex(
                name: "IX_SaleDetails_ProductID",
                table: "SaleDetails");

            migrationBuilder.DropIndex(
                name: "IX_PurchaseReturnDetails_ProductID",
                table: "PurchaseReturnDetails");

            migrationBuilder.DropIndex(
                name: "IX_PurchaseReturnDetails_PurchaseDetailID",
                table: "PurchaseReturnDetails");

            migrationBuilder.DropIndex(
                name: "IX_PurchaseReturnDetails_PurchaseID",
                table: "PurchaseReturnDetails");

            migrationBuilder.DropIndex(
                name: "IX_AccountTransactions_RefType_RefID_TransDate",
                table: "AccountTransactions");

            migrationBuilder.DropIndex(
                name: "IX_AccountTransactions_VoucherNo",
                table: "AccountTransactions");

            migrationBuilder.AlterColumn<int>(
                name: "GRNID",
                table: "SalesReturnDetails",
                type: "int",
                nullable: false,
                defaultValueSql: "((0))",
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "BalanceQty",
                table: "PurchaseDetails",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldDefaultValueSql: "((0))");

            migrationBuilder.AlterColumn<decimal>(
                name: "SIH",
                table: "Products",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true,
                defaultValueSql: "((0))",
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldDefaultValueSql: "((0))");
        }
    
        /// <summary>
        /// Adds a foreign key WITH NOCHECK, so new rows are enforced at once but a production row
        /// that already points nowhere cannot fail the migration; then marks it trusted (validating
        /// every row) only when no such orphan exists. Same name and target EF expects, so the model
        /// snapshot matches the database.
        /// </summary>
        private static void AddForeignKeyTolerantOfOrphans(
            MigrationBuilder migrationBuilder, string name, string table, string column, string principalTable, string principalColumn)
            => migrationBuilder.Sql($"""
                ALTER TABLE [dbo].[{table}] WITH NOCHECK ADD CONSTRAINT [{name}]
                    FOREIGN KEY ([{column}]) REFERENCES [dbo].[{principalTable}] ([{principalColumn}]);
                IF NOT EXISTS (SELECT 1 FROM [dbo].[{table}] c
                               WHERE c.[{column}] IS NOT NULL
                                 AND NOT EXISTS (SELECT 1 FROM [dbo].[{principalTable}] p WHERE p.[{principalColumn}] = c.[{column}]))
                    ALTER TABLE [dbo].[{table}] WITH CHECK CHECK CONSTRAINT [{name}];
                """);
    }
}
