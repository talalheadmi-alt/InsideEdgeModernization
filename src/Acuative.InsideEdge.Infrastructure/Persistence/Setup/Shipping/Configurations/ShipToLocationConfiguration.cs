using Acuative.InsideEdge.Domain.Setup.Shipping;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Shipping.Configurations;

internal sealed class ShipToLocationConfiguration : IEntityTypeConfiguration<ShipToLocation>
{
    public void Configure(EntityTypeBuilder<ShipToLocation> builder)
    {
        builder.ToTable("ship_to_location", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.ShipToLocationCd);

        builder.Property(e => e.ShipToLocationCd).HasColumnName("ship_to_location_cd").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.ShipToLocationDesc).HasColumnName("ship_to_location_desc").HasColumnType("varchar(20)").HasMaxLength(20).IsUnicode(false);
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
