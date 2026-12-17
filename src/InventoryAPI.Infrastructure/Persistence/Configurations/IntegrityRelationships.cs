using InventoryAPI.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InventoryAPI.Infrastructure.Persistence.Configurations
{
    // References between stock and sales tables that the original schema left without foreign
    // keys (added by the DatabaseIntegrity migration). None has a navigation property; they exist
    // so the database refuses a line for a product, batch or original line that does not exist.
    // All are NO ACTION: a referenced product or document cannot be deleted from under its lines.

    public class SaleDetailReferences : IEntityTypeConfiguration<SaleDetail>
    {
        public void Configure(EntityTypeBuilder<SaleDetail> builder)
            => builder.HasOne<Product>().WithMany().HasForeignKey(d => d.ProductID).OnDelete(DeleteBehavior.NoAction);
    }

    public class SalesWiseGRNDetailReferences : IEntityTypeConfiguration<SalesWiseGRNDetail>
    {
        public void Configure(EntityTypeBuilder<SalesWiseGRNDetail> builder)
        {
            builder.HasOne<Product>().WithMany().HasForeignKey(g => g.ProductID).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne<Purchase>().WithMany().HasForeignKey(g => g.PurchaseID).OnDelete(DeleteBehavior.NoAction);
        }
    }

    public class SalesReturnDetailReferences : IEntityTypeConfiguration<SalesReturnDetail>
    {
        public void Configure(EntityTypeBuilder<SalesReturnDetail> builder)
        {
            builder.HasOne<Product>().WithMany().HasForeignKey(d => d.ProductID).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne<SaleDetail>().WithMany().HasForeignKey(d => d.SalesDetailID).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne<Purchase>().WithMany().HasForeignKey(d => d.GRNID).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne<Purchase>().WithMany().HasForeignKey(d => d.PurchaseID).OnDelete(DeleteBehavior.NoAction);
        }
    }

    public class PurchaseReturnDetailReferences : IEntityTypeConfiguration<PurchaseReturnDetail>
    {
        public void Configure(EntityTypeBuilder<PurchaseReturnDetail> builder)
        {
            builder.HasOne<Product>().WithMany().HasForeignKey(d => d.ProductID).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne<PurchaseDetail>().WithMany().HasForeignKey(d => d.PurchaseDetailID).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne<Purchase>().WithMany().HasForeignKey(d => d.PurchaseID).OnDelete(DeleteBehavior.NoAction);
        }
    }

    public class AccountTransactionIndexes : IEntityTypeConfiguration<AccountTransaction>
    {
        // Every party balance, aging, ledger and trial-balance query filters on these.
        public void Configure(EntityTypeBuilder<AccountTransaction> builder)
        {
            builder.HasIndex(t => new { t.RefType, t.RefID, t.TransDate });
            builder.HasIndex(t => t.VoucherNo);
        }
    }
}
