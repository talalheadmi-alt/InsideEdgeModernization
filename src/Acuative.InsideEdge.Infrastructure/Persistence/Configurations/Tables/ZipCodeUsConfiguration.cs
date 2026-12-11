using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class ZipCodeUsConfiguration : IEntityTypeConfiguration<ZipCodeUs>
{
    public void Configure(EntityTypeBuilder<ZipCodeUs> builder)
    {
        builder.ToTable("zipcode_us", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => new { e.Zip, e.State, e.City });

        builder.Property(e => e.Zip).HasColumnName("zip").HasColumnType("char(5)").HasMaxLength(5).IsUnicode(false).IsFixedLength().IsRequired().ValueGeneratedNever();
        builder.Property(e => e.State).HasColumnName("state").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired().ValueGeneratedNever();
        builder.Property(e => e.City).HasColumnName("city").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false).IsRequired().ValueGeneratedNever();
        builder.Property(e => e.Fips).HasColumnName("fips").HasColumnType("char(5)").HasMaxLength(5).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.Latitude).HasColumnName("latitude").HasColumnType("decimal(8,6)").HasPrecision(8, 6);
        builder.Property(e => e.Longitude).HasColumnName("longitude").HasColumnType("decimal(9,6)").HasPrecision(9, 6);
        builder.Property(e => e.AreaCode).HasColumnName("area_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.ResponseTime).HasColumnName("response_time").HasColumnType("tinyint");
        builder.Property(e => e.OpsResponseTime).HasColumnName("ops_response_time").HasColumnType("tinyint");
        builder.Property(e => e.LastLine).HasColumnName("last_line").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ActiveIndicator).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('Y')");
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.DispatchZone).HasColumnName("dispatch_zone").HasColumnType("smallint");
        builder.Property(e => e.Zone).HasColumnName("zone").HasColumnType("smallint");
        builder.Property(e => e.TravelLevel).HasColumnName("travel_level").HasColumnType("int");
    }
}
