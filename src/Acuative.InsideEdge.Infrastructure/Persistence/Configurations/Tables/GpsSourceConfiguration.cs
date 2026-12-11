using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class GpsSourceConfiguration : IEntityTypeConfiguration<GpsSource>
{
    public void Configure(EntityTypeBuilder<GpsSource> builder)
    {
        builder.ToTable("gps_source", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => e.GpsSourceCode);

        builder.Property(e => e.GpsSourceCode).HasColumnName("gps_source_cd").HasColumnType("char(2)").HasMaxLength(2).IsUnicode(false).IsFixedLength().IsRequired().ValueGeneratedNever();
        builder.Property(e => e.SourceDescription).HasColumnName("source_desc").HasColumnType("varchar(25)").HasMaxLength(25).IsUnicode(false).IsRequired();
        builder.Property(e => e.ActiveIndicator).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.GuiSequence).HasColumnName("gui_sequence").HasColumnType("smallint");
    }
}
