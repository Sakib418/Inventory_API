using InventoryAPI.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InventoryAPI.Infrastructure.Persistence.Configurations
{
    public class PurchaseConfiguration : IEntityTypeConfiguration<Purchase>
    {
        public void Configure(EntityTypeBuilder<Purchase> builder)
        {
            builder.ToTable("Purchases");
            builder.HasKey(p => p.PurchaseID);

            builder.Property(p => p.InvoiceNo).HasMaxLength(20).IsRequired();
            builder.Property(p => p.SupplierInvoiceNo).HasMaxLength(50).IsRequired();
            builder.Property(p => p.Note).HasMaxLength(200);
            builder.Property(p => p.PurchaseDate).HasColumnType("datetime").HasDefaultValueSql(BusinessTimeSql.Now);

            builder.Property(p => p.Subtotal).HasPrecision(18, 2).HasDefaultValueSql("((0))");
            builder.Property(p => p.Discount).HasPrecision(18, 2).HasDefaultValueSql("((0))");
            builder.Property(p => p.VAT).HasPrecision(18, 2).HasDefaultValueSql("((0))");
            builder.Property(p => p.PaidAmount).HasPrecision(18, 2).HasDefaultValueSql("((0))");

            // Request input only: the ledger a payment came from is recorded on the Payment
            // voucher in AccountTransactions, not duplicated on the purchase.
            builder.Ignore(p => p.PaymentLedgerID);

            builder.Property(p => p.GrandTotal).HasComputedColumnSql("(([Subtotal]-[Discount])+[VAT])");
            builder.Property(p => p.DueAmount).HasComputedColumnSql("((([Subtotal]-[Discount])+[VAT])-[PaidAmount])");

            builder.HasIndex(p => p.InvoiceNo).IsUnique();

            builder.HasOne(p => p.Supplier).WithMany()
                   .HasForeignKey(p => p.SupplierID).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class PurchaseDetailConfiguration : IEntityTypeConfiguration<PurchaseDetail>
    {
        public void Configure(EntityTypeBuilder<PurchaseDetail> builder)
        {
            builder.ToTable("PurchaseDetails");
            builder.HasKey(d => d.PurchaseDetailID);

            builder.Property(d => d.Quantity).HasPrecision(18, 2);
            builder.Property(d => d.UnitPrice).HasPrecision(18, 2);
            builder.Property(d => d.BalanceQty).HasPrecision(18, 2).HasDefaultValueSql("((0))");
            builder.Property(d => d.LineTotal).HasComputedColumnSql("([Quantity]*[UnitPrice])");

            builder.HasOne(d => d.Purchase).WithMany(p => p.PurchaseDetails)
                   .HasForeignKey(d => d.PurchaseID).OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(d => d.Product).WithMany()
                   .HasForeignKey(d => d.ProductID).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class PurchaseReturnConfiguration : IEntityTypeConfiguration<PurchaseReturn>
    {
        public void Configure(EntityTypeBuilder<PurchaseReturn> builder)
        {
            builder.ToTable("PurchaseReturns");
            builder.HasKey(r => r.PurchaseReturnID);

            builder.Property(r => r.PurchaseReturnNo).HasMaxLength(20).IsRequired();
            builder.Property(r => r.ReturnDate).HasColumnType("datetime").HasDefaultValueSql(BusinessTimeSql.Now);
            builder.Property(r => r.Reason).HasMaxLength(255);
            builder.Property(r => r.UserID).HasColumnType("varchar(100)");
            builder.Property(r => r.TotalReturnAmount).HasPrecision(18, 2);

            builder.HasIndex(r => r.PurchaseReturnNo).IsUnique();

            builder.HasOne(r => r.Purchase).WithMany()
                   .HasForeignKey(r => r.PurchaseID).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class PurchaseReturnDetailConfiguration : IEntityTypeConfiguration<PurchaseReturnDetail>
    {
        public void Configure(EntityTypeBuilder<PurchaseReturnDetail> builder)
        {
            builder.ToTable("PurchaseReturnDetails");
            builder.HasKey(d => d.PRDetailID);

            builder.Property(d => d.Quantity).HasPrecision(18, 2);
            builder.Property(d => d.UnitPrice).HasPrecision(18, 2);
            builder.Property(d => d.Subtotal).HasComputedColumnSql("([Quantity]*[UnitPrice])");

            builder.HasOne(d => d.PurchaseReturn).WithMany(r => r.PurchaseReturnDetails)
                   .HasForeignKey(d => d.PurchaseReturnID).OnDelete(DeleteBehavior.Cascade);
        }
    }

    public class QuotationHeaderConfiguration : IEntityTypeConfiguration<QuotationHeader>
    {
        public void Configure(EntityTypeBuilder<QuotationHeader> builder)
        {
            builder.ToTable("QuotationHeader");
            builder.HasKey(q => q.QuotationHeaderID);

            builder.Property(q => q.QuotationNo).HasMaxLength(30).IsRequired();
            builder.Property(q => q.QuotationDate).HasColumnType("datetime").HasDefaultValueSql(BusinessTimeSql.Now);
            builder.Property(q => q.TotalAmount).HasPrecision(18, 2);
            builder.Property(q => q.VatPercent).HasPrecision(18, 2);
            builder.Property(q => q.GrandTotal).HasPrecision(18, 2);
            builder.Property(q => q.UserID).HasMaxLength(50);
            builder.Property(q => q.IsSendMail).HasDefaultValueSql("((0))").HasSentinel(null);
            builder.Property(q => q.Email).HasMaxLength(200);
        }
    }

    public class QuotationDetailConfiguration : IEntityTypeConfiguration<QuotationDetail>
    {
        public void Configure(EntityTypeBuilder<QuotationDetail> builder)
        {
            builder.ToTable("QuotationDetails");
            builder.HasKey(d => d.QuotationDetailsID);

            builder.Property(d => d.Quantity).HasPrecision(18, 2);
            builder.Property(d => d.UnitPrice).HasPrecision(18, 2);
            builder.Property(d => d.NetAmount).HasPrecision(18, 2);

            builder.HasOne(d => d.QuotationHeader).WithMany(q => q.QuotationDetails)
                   .HasForeignKey(d => d.QuotationHeaderID).OnDelete(DeleteBehavior.Cascade);
        }
    }
}
