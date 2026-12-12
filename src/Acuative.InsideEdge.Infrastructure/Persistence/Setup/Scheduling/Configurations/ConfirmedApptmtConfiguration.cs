using Acuative.InsideEdge.Domain.Setup.Scheduling;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Scheduling.Configurations;

internal sealed class ConfirmedApptmtConfiguration : IEntityTypeConfiguration<ConfirmedApptmt>
{
    public void Configure(EntityTypeBuilder<ConfirmedApptmt> builder)
    {
        builder.ToTable("confirmed_apptmt", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.ConfirmedApptmtInd);

        builder.Property(e => e.ConfirmedApptmtInd).HasColumnName("confirmed_apptmt_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.ConfirmedApptmtDesc).HasColumnName("confirmed_apptmt_desc").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.DueTime).HasColumnName("due_time").HasColumnType("char(8)").HasMaxLength(8).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.StartTimeMinutes).HasColumnName("start_time_minutes").HasColumnType("int");
    }
}
