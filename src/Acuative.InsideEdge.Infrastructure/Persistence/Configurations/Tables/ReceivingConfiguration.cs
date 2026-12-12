using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class ReceivingConfiguration : IEntityTypeConfiguration<Receiving>
{
    public void Configure(EntityTypeBuilder<Receiving> builder)
    {
        builder.ToTable("receiving", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => e.ReceivingNumber);

        builder.Property(e => e.ReceivingNumber).HasColumnName("receiving_num").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.WarehouseId).HasColumnName("whse_id").HasColumnType("int");
        builder.Property(e => e.ReceivedDate).HasColumnName("received_dt").HasColumnType("smalldatetime");
    }
}
