using Acuative.InsideEdge.Domain.Setup.Telecom;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Telecom.Configurations;

internal sealed class CircuitInterfaceTypeConfiguration : IEntityTypeConfiguration<CircuitInterfaceType>
{
    public void Configure(EntityTypeBuilder<CircuitInterfaceType> builder)
    {
        builder.ToTable("circuit_interface_type", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => new { e.ConnectorTypeCd, e.InterfaceTypeCd });

        builder.Property(e => e.ConnectorTypeCd).HasColumnName("connector_type_cd").HasColumnType("char(8)").HasMaxLength(8).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.InterfaceTypeCd).HasColumnName("interface_type_cd").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
