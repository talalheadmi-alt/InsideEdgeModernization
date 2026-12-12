using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class OrderProductChangeConfiguration : IEntityTypeConfiguration<OrderProductChange>
{
    public void Configure(EntityTypeBuilder<OrderProductChange> builder)
    {
        builder.ToTable("order_prod_chg", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => new { e.OpsTicketNumber, e.LastChangedDate });

        builder.Property(e => e.OpsTicketNumber).HasColumnName("ops_tkt_num").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.LastChangedDate).HasColumnName("last_changed_dt").HasColumnType("datetime").ValueGeneratedNever();
        builder.Property(e => e.ReasonCodeType).HasColumnName("reason_cd_type").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ReasonCode).HasColumnName("reason_cd").HasColumnType("char(8)").HasMaxLength(8).IsUnicode(false).IsFixedLength();
    }
}
