using Acuative.InsideEdge.Domain.Setup.Administration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Administration.Configurations;

internal sealed class AppVersionConfiguration : IEntityTypeConfiguration<AppVersion>
{
    public void Configure(EntityTypeBuilder<AppVersion> builder)
    {
        builder.ToTable("version", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.VersionNum);

        builder.Property(e => e.VersionNum).HasColumnName("version_num").HasColumnType("char(8)").HasMaxLength(8).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.VersionDt).HasColumnName("version_dt").HasColumnType("smalldatetime");
        builder.Property(e => e.Comments).HasColumnName("comments").HasColumnType("varchar(500)").HasMaxLength(500).IsUnicode(false);
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
