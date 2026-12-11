using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class EmployeeShiftRecurrenceConfiguration : IEntityTypeConfiguration<EmployeeShiftRecurrence>
{
    public void Configure(EntityTypeBuilder<EmployeeShiftRecurrence> builder)
    {
        builder.ToTable("emp_shift_recurrence", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => e.Recurrence);

        builder.Property(e => e.Recurrence).HasColumnName("recurrence").HasColumnType("char(5)").HasMaxLength(5).IsUnicode(false).IsFixedLength().IsRequired().ValueGeneratedNever();
        builder.Property(e => e.RecurrenceDescription).HasColumnName("recurrence_desc").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false).IsRequired();
        builder.Property(e => e.ActiveIndicator).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('Y')");
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
