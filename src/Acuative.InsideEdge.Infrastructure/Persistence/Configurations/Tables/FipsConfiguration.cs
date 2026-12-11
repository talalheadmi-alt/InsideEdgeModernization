using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class FipsConfiguration : IEntityTypeConfiguration<Fips>
{
    public void Configure(EntityTypeBuilder<Fips> builder)
    {
        builder.ToTable("fips", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => e.Code);

        builder.Property(e => e.Code).HasColumnName("fips").HasColumnType("char(5)").HasMaxLength(5).IsUnicode(false).IsFixedLength().IsRequired().ValueGeneratedNever();
        builder.Property(e => e.County).HasColumnName("county").HasColumnType("varchar(25)").HasMaxLength(25).IsUnicode(false).IsRequired();
        builder.Property(e => e.Zone).HasColumnName("zone").HasColumnType("smallint");
        builder.Property(e => e.SalesZone).HasColumnName("sales_zone").HasColumnType("smallint");
        builder.Property(e => e.HoursPastGmt).HasColumnName("hours_past_gmt").HasColumnType("smallint");
        builder.Property(e => e.DayLightSavingIndicator).HasColumnName("day_light_saving_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.State).HasColumnName("state").HasColumnType("char(2)").HasMaxLength(2).IsUnicode(false).IsFixedLength();
    }
}
