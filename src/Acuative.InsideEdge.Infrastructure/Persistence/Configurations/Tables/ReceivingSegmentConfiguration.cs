using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class ReceivingSegmentConfiguration : IEntityTypeConfiguration<ReceivingSegment>
{
    public void Configure(EntityTypeBuilder<ReceivingSegment> builder)
    {
        builder.ToTable("recv_seg", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => new { e.ReceivingNumber, e.ProductId, e.ManufacturerId, e.ClientOwnedIndicator, e.LineItemNumber });

        builder.Property(e => e.ReceivingNumber).HasColumnName("receiving_num").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.ProductId).HasColumnName("product_id").HasColumnType("varchar(36)").HasMaxLength(36).IsUnicode(false).IsRequired().ValueGeneratedNever();
        builder.Property(e => e.ManufacturerId).HasColumnName("manuf_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.ClientOwnedIndicator).HasColumnName("client_owned_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().ValueGeneratedNever();
        builder.Property(e => e.LineItemNumber).HasColumnName("line_item_num").HasColumnType("smallint").ValueGeneratedNever();
        builder.Property(e => e.ClientId).HasColumnName("client_id").HasColumnType("int");
        builder.Property(e => e.ContractCode).HasColumnName("contract_cd").HasColumnType("varchar(18)").HasMaxLength(18).IsUnicode(false);
    }
}
