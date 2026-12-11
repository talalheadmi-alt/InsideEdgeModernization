using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class ZipCodeCanadaConfiguration : IEntityTypeConfiguration<ZipCodeCanada>
{
    public void Configure(EntityTypeBuilder<ZipCodeCanada> builder)
    {
        builder.ToTable("zipcode_canada", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => new { e.Zip, e.State, e.City });

        builder.Property(e => e.Zip).HasColumnName("zip").HasColumnType("char(6)").HasMaxLength(6).IsUnicode(false).IsFixedLength().IsRequired().ValueGeneratedNever();
        builder.Property(e => e.State).HasColumnName("state").HasColumnType("char(2)").HasMaxLength(2).IsUnicode(false).IsFixedLength().IsRequired().ValueGeneratedNever();
        builder.Property(e => e.City).HasColumnName("city").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false).IsRequired().ValueGeneratedNever();
        builder.Property(e => e.Latitude).HasColumnName("latitude").HasColumnType("decimal(8,6)").HasPrecision(8, 6);
        builder.Property(e => e.Longitude).HasColumnName("longitude").HasColumnType("decimal(9,6)").HasPrecision(9, 6);
        builder.Property(e => e.TimeZone).HasColumnName("time_zone").HasColumnType("char(2)").HasMaxLength(2).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.DaylightSavingTime).HasColumnName("dst").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.Overlay).HasColumnName("overlay").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ResponseTime).HasColumnName("response_time").HasColumnType("tinyint");
        builder.Property(e => e.Zone).HasColumnName("zone").HasColumnType("smallint");
        builder.Property(e => e.AreaCode).HasColumnName("area_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.ActiveIndicator).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.DispatchZone).HasColumnName("dispatch_zone").HasColumnType("smallint");
    }
}
