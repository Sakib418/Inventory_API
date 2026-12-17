using InventoryAPI.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InventoryAPI.Infrastructure.Persistence.Configurations
{
    public class DocumentNumberCounterConfiguration : IEntityTypeConfiguration<DocumentNumberCounter>
    {
        public void Configure(EntityTypeBuilder<DocumentNumberCounter> builder)
        {
            builder.ToTable("DocumentNumberCounters");
            builder.HasKey(c => new { c.Series, c.Period });

            builder.Property(c => c.Series).HasColumnType("varchar(4)");
            builder.Property(c => c.Period).HasColumnType("varchar(8)");
        }
    }
}
