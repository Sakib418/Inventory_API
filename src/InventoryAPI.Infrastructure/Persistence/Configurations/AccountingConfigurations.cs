using InventoryAPI.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InventoryAPI.Infrastructure.Persistence.Configurations
{
    public class AccountTransactionConfiguration : IEntityTypeConfiguration<AccountTransaction>
    {
        public void Configure(EntityTypeBuilder<AccountTransaction> builder)
        {
            builder.ToTable("AccountTransactions");
            builder.HasKey(t => t.TransactionID);

            builder.Property(t => t.TransDate).HasColumnType("date");
            builder.Property(t => t.VoucherNo).HasMaxLength(30).IsRequired();
            builder.Property(t => t.TransType).HasColumnType("varchar(10)").IsRequired();
            builder.Property(t => t.RefType).HasColumnType("varchar(20)").IsRequired();
            builder.Property(t => t.PaymentMethod).HasColumnType("varchar(20)").IsRequired();
            builder.Property(t => t.ChequeNo).HasMaxLength(50);
            builder.Property(t => t.ChequeDate).HasColumnType("date");
            builder.Property(t => t.Amount).HasPrecision(18, 2);
            builder.Property(t => t.DrCrType).HasColumnType("char(2)").IsRequired();
            builder.Property(t => t.UserID).HasMaxLength(200).IsRequired();
            builder.Property(t => t.CreatedDate).HasColumnType("datetime").HasDefaultValueSql(BusinessTimeSql.Now);

            // Not a column: usp_InsertAccountTransaction_Fix takes it as a parameter and uses it
            // to derive the contra leg, which it writes as a second row.
            builder.Ignore(t => t.OtherLedgerID);

            builder.HasOne<GeneralLedger>().WithMany()
                   .HasForeignKey(t => t.PaymentLedger).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class GeneralLedgerConfiguration : IEntityTypeConfiguration<GeneralLedger>
    {
        public void Configure(EntityTypeBuilder<GeneralLedger> builder)
        {
            builder.ToTable("GeneralLedger");
            builder.HasKey(l => l.LedgerID);

            builder.Property(l => l.LedgerName).HasMaxLength(255).IsRequired();
            builder.Property(l => l.LedgerType).HasMaxLength(80).IsRequired();
            builder.Property(l => l.OpeningBalance).HasPrecision(18, 3).HasDefaultValueSql("((0))");
        }
    }

    public class ReferenceTypeConfiguration : IEntityTypeConfiguration<ReferenceType>
    {
        public void Configure(EntityTypeBuilder<ReferenceType> builder)
        {
            builder.ToTable("ReferenceType");
            builder.HasKey(r => r.RefTypeID);

            // Ids are assigned by the seed data, not by the database.
            builder.Property(r => r.RefTypeID).ValueGeneratedNever();
            builder.Property(r => r.RefTypeName).HasColumnType("varchar(50)").IsRequired();

            builder.HasIndex(r => r.RefTypeName).IsUnique();
        }
    }

    public class MenuConfiguration : IEntityTypeConfiguration<Menu>
    {
        public void Configure(EntityTypeBuilder<Menu> builder)
        {
            builder.ToTable("Menus");
            builder.HasKey(m => m.MenuId);

            builder.Property(m => m.Title).HasMaxLength(100).IsRequired();
            builder.Property(m => m.Url).HasMaxLength(200);
            builder.Property(m => m.Icon).HasMaxLength(50);
            builder.Property(m => m.SortOrder).HasDefaultValueSql("((0))");
            builder.Property(m => m.IsActive).HasDefaultValueSql("((1))").HasSentinel(null);
            builder.Property(m => m.CreatedAt).HasColumnType("datetime").HasDefaultValueSql(BusinessTimeSql.Now);
            builder.Property(m => m.UpdatedAt).HasColumnType("datetime").HasDefaultValueSql(BusinessTimeSql.Now);

            builder.HasOne(m => m.Parent).WithMany(m => m.Children)
                   .HasForeignKey(m => m.ParentMenuId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class MenuRoleConfiguration : IEntityTypeConfiguration<MenuRole>
    {
        public void Configure(EntityTypeBuilder<MenuRole> builder)
        {
            builder.ToTable("MenuRoles");
            builder.HasKey(mr => mr.MenuRoleId);

            builder.HasOne(mr => mr.Menu).WithMany(m => m.MenuRoles)
                   .HasForeignKey(mr => mr.MenuId).OnDelete(DeleteBehavior.Cascade);

            // RoleId is a raw Guid on the Domain entity, so the relationship to AspNetRoles is
            // declared here in Infrastructure, where Identity is available.
            builder.HasOne<IdentityRole<Guid>>().WithMany()
                   .HasForeignKey(mr => mr.RoleId).OnDelete(DeleteBehavior.Cascade);
        }
    }
}
