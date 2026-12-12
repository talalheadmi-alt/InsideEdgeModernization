using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class OrderLaborSegmentConfiguration : IEntityTypeConfiguration<OrderLaborSegment>
{
    public void Configure(EntityTypeBuilder<OrderLaborSegment> builder)
    {
        builder.ToTable("order_labor_seg", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => new { e.OlsTicketNumber, e.LaborCode });

        builder.Property(e => e.OlsTicketNumber).HasColumnName("ols_tkt_num").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.LaborCode).HasColumnName("labor_cd").HasColumnType("varchar(24)").HasMaxLength(24).IsUnicode(false).IsRequired().ValueGeneratedNever();
    }
}
