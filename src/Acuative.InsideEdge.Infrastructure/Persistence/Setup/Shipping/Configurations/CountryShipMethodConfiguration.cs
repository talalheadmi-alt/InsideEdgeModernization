using Acuative.InsideEdge.Domain.Setup.Geography;
using Acuative.InsideEdge.Domain.Setup.Shipping;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Shipping.Configurations;

internal sealed class CountryShipMethodConfiguration : IEntityTypeConfiguration<CountryShipMethod>
{
    public void Configure(EntityTypeBuilder<CountryShipMethod> builder)
    {
        builder.ToTable("country_ship_method", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.ShipMethodId);

        builder.Property(e => e.ShipMethodId).HasColumnName("ship_method_id").HasColumnType("int").ValueGeneratedOnAdd();
        builder.Property(e => e.Country).HasColumnName("country").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ShipCd).HasColumnName("ship_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.TransitDays).HasColumnName("transit_days").HasColumnType("tinyint");
        builder.Property(e => e.DiscountPct).HasColumnName("discount_pct").HasColumnType("decimal(5,2)").HasPrecision(5, 2);
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
