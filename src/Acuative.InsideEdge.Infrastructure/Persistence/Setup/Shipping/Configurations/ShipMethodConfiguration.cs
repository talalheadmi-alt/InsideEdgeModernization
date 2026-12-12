using Acuative.InsideEdge.Domain.Setup.Shipping;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Shipping.Configurations;

internal sealed class ShipMethodConfiguration : IEntityTypeConfiguration<ShipMethod>
{
    public void Configure(EntityTypeBuilder<ShipMethod> builder)
    {
        builder.ToTable("ship_method", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.ShipCd);

        builder.Property(e => e.ShipCd).HasColumnName("ship_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.ShipDesc).HasColumnName("ship_desc").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.DiscountPct).HasColumnName("discount_pct").HasColumnType("decimal(5,2)").HasPrecision(5, 2);
        builder.Property(e => e.BusinessDays).HasColumnName("business_days").HasColumnType("tinyint");
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.CarrierCd).HasColumnName("carrier_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.MarkupPct).HasColumnName("markup_pct").HasColumnType("decimal(5,2)").HasPrecision(5, 2);
    }
}
