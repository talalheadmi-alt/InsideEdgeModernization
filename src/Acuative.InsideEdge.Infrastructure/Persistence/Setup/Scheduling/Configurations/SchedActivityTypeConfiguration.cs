using Acuative.InsideEdge.Domain.Setup.Scheduling;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Scheduling.Configurations;

internal sealed class SchedActivityTypeConfiguration : IEntityTypeConfiguration<SchedActivityType>
{
    public void Configure(EntityTypeBuilder<SchedActivityType> builder)
    {
        builder.ToTable("sched_activity_type", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.ActivityType);

        builder.Property(e => e.ActivityType).HasColumnName("activity_type").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.ActivityDesc).HasColumnName("activity_desc").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.WorkTimeInd).HasColumnName("work_time_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.CommentsReq).HasColumnName("comments_req").HasColumnType("bit");
    }
}
