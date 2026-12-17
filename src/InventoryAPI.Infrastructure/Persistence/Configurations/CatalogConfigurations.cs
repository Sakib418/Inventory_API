using InventoryAPI.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InventoryAPI.Infrastructure.Persistence.Configurations
{
    public class BrandConfiguration : IEntityTypeConfiguration<Brand>
    {
        public void Configure(EntityTypeBuilder<Brand> builder)
        {
            builder.ToTable("Brands");
            builder.HasKey(b => b.BrandID);

            builder.Property(b => b.BrandName).HasMaxLength(250).IsRequired();
            builder.Property(b => b.CreatedAt).HasColumnType("datetime");

            builder.HasIndex(b => b.BrandName).IsUnique();
        }
    }

    public class CategoryConfiguration : IEntityTypeConfiguration<Category>
    {
        public void Configure(EntityTypeBuilder<Category> builder)
        {
            builder.ToTable("Categories");
            builder.HasKey(c => c.CategoryID);

            builder.Property(c => c.CategoryName).HasMaxLength(250).IsRequired();
            builder.Property(c => c.CreatedAt).HasColumnType("datetime");
            builder.Property(c => c.UpdatedAt).HasColumnType("datetime");

            builder.HasIndex(c => c.CategoryName).IsUnique();
        }
    }

    public class CategoryHistoryConfiguration : IEntityTypeConfiguration<CategoryHistory>
    {
        public void Configure(EntityTypeBuilder<CategoryHistory> builder)
        {
            builder.ToTable("CategoryHistory");
            builder.HasKey(h => h.HistoryID);

            builder.Property(h => h.CategoryName).HasMaxLength(100);
            builder.Property(h => h.ActionType).HasMaxLength(20);
            builder.Property(h => h.ActionDate).HasColumnType("datetime").HasDefaultValueSql(BusinessTimeSql.Now);
            builder.Property(h => h.CreateAt).HasColumnType("datetime");
            builder.Property(h => h.UpdatedAt).HasColumnType("datetime");
        }
    }

    public class ProductConfiguration : IEntityTypeConfiguration<Product>
    {
        public void Configure(EntityTypeBuilder<Product> builder)
        {
            builder.ToTable("Products");
            builder.HasKey(p => p.ProductID);

            builder.Property(p => p.ProductCode).HasMaxLength(40).IsRequired();
            builder.Property(p => p.ProductDescription).HasMaxLength(200).IsRequired();
            builder.Property(p => p.MeasureUnit).HasMaxLength(20);
            builder.Property(p => p.Barcode).HasMaxLength(100);
            builder.Property(p => p.Size).HasMaxLength(50);
            builder.Property(p => p.Code).HasColumnType("varchar(50)");
            builder.Property(p => p.Model).HasColumnType("varchar(250)");
            builder.Property(p => p.SalePrice).HasPrecision(18, 2);
            builder.Property(p => p.SIH).HasPrecision(18, 2).HasDefaultValueSql("((0))");
            builder.Property(p => p.IsActive).HasDefaultValueSql("((1))").HasSentinel(null);
            builder.Property(p => p.EnteredOn).HasColumnType("datetime").HasDefaultValueSql(BusinessTimeSql.Now);

            builder.HasIndex(p => p.ProductCode).IsUnique();

            builder.HasOne(p => p.Category).WithMany()
                   .HasForeignKey(p => p.CategoryID).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(p => p.Brand).WithMany()
                   .HasForeignKey(p => p.BrandID).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class CompanyConfiguration : IEntityTypeConfiguration<Company>
    {
        public void Configure(EntityTypeBuilder<Company> builder)
        {
            builder.ToTable("Company");
            builder.HasKey(c => c.CompanyID);

            builder.Property(c => c.CompanyName).HasMaxLength(350).IsRequired();
            builder.Property(c => c.Phone).HasMaxLength(100);
            builder.Property(c => c.Email).HasMaxLength(255);
            builder.Property(c => c.Address).HasMaxLength(255);
        }
    }

    public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
    {
        public void Configure(EntityTypeBuilder<Customer> builder)
        {
            builder.ToTable("Customers");
            builder.HasKey(c => c.CustomerID);

            builder.Property(c => c.CustomerName).HasMaxLength(255).IsRequired();
            builder.Property(c => c.Phone).HasMaxLength(50);
            builder.Property(c => c.Email).HasMaxLength(120);
            builder.Property(c => c.Address).HasMaxLength(255);
            builder.Property(c => c.CreditPeriod).HasDefaultValueSql("((0))");
            builder.Property(c => c.OpeningBalance).HasPrecision(18, 2).HasDefaultValueSql("((0))");
            builder.Property(c => c.OutstandingBalance).HasPrecision(18, 2).HasDefaultValueSql("((0))");

            // The physical column is lower-cased; keep the DB name literal so the stored
            // procedures that reference it keep working.
            builder.Property(c => c.CreditLimit)
                   .HasColumnName("creditLimit").HasPrecision(18, 0).HasDefaultValueSql("((0))");

            builder.Property(c => c.CreateAt).HasColumnType("datetime");
        }
    }

    public class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
    {
        public void Configure(EntityTypeBuilder<Supplier> builder)
        {
            builder.ToTable("Suppliers");
            builder.HasKey(s => s.SupplierID);

            builder.Property(s => s.SupplierName).HasMaxLength(255).IsRequired();
            builder.Property(s => s.Phone).HasMaxLength(50);
            builder.Property(s => s.Email).HasMaxLength(120);
            builder.Property(s => s.Address).HasMaxLength(255);
            builder.Property(s => s.OpeningBalance).HasPrecision(18, 2).HasDefaultValueSql("((0))");
            builder.Property(s => s.OutstandingBalance).HasPrecision(18, 2).HasDefaultValueSql("((0))");
            builder.Property(s => s.CreateAt).HasColumnType("datetime");
        }
    }
}
