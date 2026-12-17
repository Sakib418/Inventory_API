using InventoryAPI.Application.DTOs.AccountTransactions;
using InventoryAPI.Application.DTOs.Menu;
using InventoryAPI.Application.DTOs.Purchase;
using InventoryAPI.Application.DTOs.Sales;
using Microsoft.EntityFrameworkCore;

namespace InventoryAPI.Infrastructure.Persistence.Configurations
{
    /// <summary>
    /// Shapes returned by stored procedures. They must be part of the model so
    /// <see cref="SqlHelper.ExecuteSpSelectAsync{T}"/> can materialise rows through
    /// <c>Set&lt;T&gt;().FromSqlRaw(...)</c>, but they are not tables.
    /// <para>
    /// <c>HasNoKey()</c> alone is not enough — EF would still generate a table for any type with
    /// a discoverable key. <c>ToView(null)</c> is what keeps them out of the migrations.
    /// </para>
    /// </summary>
    internal static class SpResultTypes
    {
        private static readonly Type[] Types =
        {
            typeof(AccountTransactionsDTO),
            typeof(DailyCashInHand),
            typeof(DashboardDto),
            typeof(PurchaseDto),
            typeof(SupplierPurchaseInvoiceDto),
            typeof(InvoiceWisePurchaseDetailDTO),
            typeof(PurchaseReturnDTO),
            typeof(ItemWiseGRN),
            typeof(SalesDTO),
            typeof(SalesReturnDTO),
            typeof(CustomerWiseSalesInvoiceDTO),
            typeof(InvoiceWiseSaleDetailDTO),
        };

        public static void Apply(ModelBuilder builder)
        {
            foreach (var type in Types)
            {
                builder.Entity(type, e =>
                {
                    e.HasNoKey();
                    e.ToView(null);
                });
            }
        }
    }
}
