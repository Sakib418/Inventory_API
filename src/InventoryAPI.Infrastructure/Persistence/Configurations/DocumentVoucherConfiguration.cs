using InventoryAPI.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InventoryAPI.Infrastructure.Persistence.Configurations
{
    /// <summary>
    /// Written only by the posting procedures and usp_ReverseDocument. A table, not columns on
    /// AccountTransactions: procedures may reference a table that a later migration creates, but
    /// not a column, which would break building an empty database (see Sql/README.md).
    /// </summary>
    public class DocumentVoucherConfiguration : IEntityTypeConfiguration<DocumentVoucher>
    {
        public void Configure(EntityTypeBuilder<DocumentVoucher> builder)
        {
            builder.ToTable("DocumentVouchers");
            builder.HasKey(d => d.VoucherNo);
            builder.Property(d => d.VoucherNo).HasMaxLength(30);
            builder.Property(d => d.SourceType).HasColumnType("varchar(20)").IsRequired();
            builder.Property(d => d.ReversalVoucherNo).HasMaxLength(30);
            builder.HasIndex(d => new { d.SourceType, d.SourceID });
        }
    }
}
