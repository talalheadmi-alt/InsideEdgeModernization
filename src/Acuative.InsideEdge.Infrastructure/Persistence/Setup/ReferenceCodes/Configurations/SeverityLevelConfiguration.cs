using Acuative.InsideEdge.Domain.Setup.ReferenceCodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.ReferenceCodes.Configurations;

internal sealed class SeverityLevelConfiguration : IEntityTypeConfiguration<SeverityLevel>
{
    public void Configure(EntityTypeBuilder<SeverityLevel> builder)
    {
        builder.ToTable("severity_level", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.SeverityLevelId);

        builder.Property(e => e.SeverityLevelId).HasColumnName("severity_level_id").HasColumnType("tinyint").ValueGeneratedNever();
        builder.Property(e => e.ResponseMinutes).HasColumnName("response_minutes").HasColumnType("int");
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.SeverityLevelDesc).HasColumnName("severity_level_desc").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.ResolveMinutes).HasColumnName("resolve_minutes").HasColumnType("int");
        builder.Property(e => e.SendResponseAlert).HasColumnName("send_response_alert").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.SendResolveAlert).HasColumnName("send_resolve_alert").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
    }
}
