using InventoryAPI.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InventoryAPI.Infrastructure.Persistence.Configurations
{
    public class SaleConfiguration : IEntityTypeConfiguration<Sale>
    {
        public void Configure(EntityTypeBuilder<Sale> builder)
        {
            builder.ToTable("Sales");
            builder.HasKey(s => s.SaleID);

            builder.Property(s => s.InvoiceNo).HasMaxLength(20).IsRequired();
            builder.Property(s => s.SaleDate).HasColumnType("datetime").HasDefaultValueSql(BusinessTimeSql.Now);

            builder.Property(s => s.Subtotal).HasPrecision(18, 2).HasDefaultValueSql("((0))");
            builder.Property(s => s.Discount).HasPrecision(18, 2).HasDefaultValueSql("((0))");
            builder.Property(s => s.VAT).HasPrecision(18, 2).HasDefaultValueSql("((0))");
            builder.Ignore(s => s.VatPercent); // request input only
            builder.Property(s => s.PaidAmount).HasPrecision(18, 2).HasDefaultValueSql("((0))");

            builder.Property(s => s.GrandTotal).HasComputedColumnSql("(([Subtotal]-[Discount])+[VAT])");
            builder.Property(s => s.DueAmount).HasComputedColumnSql("((([Subtotal]-[Discount])+[VAT])-[PaidAmount])");

            builder.Property(s => s.ChequeNo).HasMaxLength(50);
            builder.Property(s => s.ChequeDate).HasColumnType("datetime");

            builder.HasIndex(s => s.InvoiceNo).IsUnique();

            builder.HasOne(s => s.Customer).WithMany()
                   .HasForeignKey(s => s.CustomerID).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class SaleDetailConfiguration : IEntityTypeConfiguration<SaleDetail>
    {
        public void Configure(EntityTypeBuilder<SaleDetail> builder)
        {
            builder.ToTable("SaleDetails");
            builder.HasKey(d => d.SaleDetailID);

            builder.Property(d => d.Quantity).HasPrecision(18, 2);
            builder.Property(d => d.UnitPrice).HasPrecision(18, 2);
            builder.Property(d => d.ItemDiscount).HasPrecision(18, 2).HasDefaultValueSql("((0))");
            // ItemDiscount is a percentage; the line total is net of it (it used to ignore it).
            builder.Property(d => d.LineTotal)
                .HasComputedColumnSql("(CONVERT([decimal](18,2),([Quantity]*[UnitPrice])*((100)-isnull([ItemDiscount],(0)))/(100)))");

            builder.HasOne(d => d.Sale).WithMany(s => s.SaleDetails)
                   .HasForeignKey(d => d.SaleID).OnDelete(DeleteBehavior.Cascade);
        }
    }

    public class SalesWiseGRNDetailConfiguration : IEntityTypeConfiguration<SalesWiseGRNDetail>
    {
        public void Configure(EntityTypeBuilder<SalesWiseGRNDetail> builder)
        {
            builder.ToTable("SalesWiseGRNDetails");
            builder.HasKey(g => g.SalesWiseGRNDetailId);

            builder.Property(g => g.SalesQty).HasPrecision(18, 2);

            builder.HasOne<Sale>().WithMany(s => s.SalesWiseGRNDetails)
                   .HasForeignKey(g => g.SalesInvoiceID).OnDelete(DeleteBehavior.Cascade);
        }
    }

    public class SalesReturnConfiguration : IEntityTypeConfiguration<SalesReturn>
    {
        public void Configure(EntityTypeBuilder<SalesReturn> builder)
        {
            builder.ToTable("SalesReturns");
            builder.HasKey(r => r.SalesReturnID);

            builder.Property(r => r.SalesReturnNo).HasMaxLength(20).IsRequired();
            builder.Property(r => r.ReturnDate).HasColumnType("datetime").HasDefaultValueSql(BusinessTimeSql.Now);
            builder.Property(r => r.Reason).HasMaxLength(255);
            builder.Property(r => r.UserID).HasColumnType("varchar(75)");
            builder.Property(r => r.TotalReturnAmount).HasPrecision(18, 2);

            builder.HasIndex(r => r.SalesReturnNo).IsUnique();

            builder.HasOne(r => r.Sale).WithMany()
                   .HasForeignKey(r => r.SaleID).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class SalesReturnDetailConfiguration : IEntityTypeConfiguration<SalesReturnDetail>
    {
        public void Configure(EntityTypeBuilder<SalesReturnDetail> builder)
        {
            builder.ToTable("SalesReturnDetails");
            builder.HasKey(d => d.SRDetailID);

            builder.Property(d => d.Quantity).HasPrecision(18, 2);
            builder.Property(d => d.UnitPrice).HasPrecision(18, 2);
            builder.Property(d => d.Subtotal).HasComputedColumnSql("([Quantity]*[UnitPrice])");

            builder.HasOne(d => d.SalesReturn).WithMany(r => r.SalesReturnDetails)
                   .HasForeignKey(d => d.SalesReturnID).OnDelete(DeleteBehavior.Cascade);
        }
    }
}
