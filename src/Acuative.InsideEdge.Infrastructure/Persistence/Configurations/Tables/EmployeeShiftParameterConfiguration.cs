using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class EmployeeShiftParameterConfiguration : IEntityTypeConfiguration<EmployeeShiftParameter>
{
    public void Configure(EntityTypeBuilder<EmployeeShiftParameter> builder)
    {
        builder.ToTable("emp_shift_param", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => e.EmployeeId);

        builder.Property(e => e.EmployeeId).HasColumnName("emp_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.TravelToHours).HasColumnName("travel_to_hrs").HasColumnType("decimal(7,2)").HasPrecision(7, 2).HasDefaultValueSql("((0))").HasSentinel(0m);
        builder.Property(e => e.TravelFromHours).HasColumnName("travel_from_hrs").HasColumnType("decimal(7,2)").HasPrecision(7, 2).HasDefaultValueSql("((0))").HasSentinel(0m);
        builder.Property(e => e.TravelMaximumHours).HasColumnName("travel_max_hrs").HasColumnType("decimal(7,2)").HasPrecision(7, 2).HasDefaultValueSql("((0))").HasSentinel(0m);
        builder.Property(e => e.StartTime).HasColumnName("start_time").HasColumnType("char(5)").HasMaxLength(5).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.EndTime).HasColumnName("end_time").HasColumnType("char(5)").HasMaxLength(5).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.SnapTimeHours).HasColumnName("snap_time_hrs").HasColumnType("decimal(7,2)").HasPrecision(7, 2).HasDefaultValueSql("((0))").HasSentinel(0m);
        builder.Property(e => e.CostKilometer).HasColumnName("cost_km").HasColumnType("decimal(7,2)").HasPrecision(7, 2).HasDefaultValueSql("((0))").HasSentinel(0m);
        builder.Property(e => e.CostHours).HasColumnName("cost_hrs").HasColumnType("decimal(7,2)").HasPrecision(7, 2).HasDefaultValueSql("((0))").HasSentinel(0m);
        builder.Property(e => e.CostOvertime).HasColumnName("cost_ot").HasColumnType("decimal(7,2)").HasPrecision(7, 2).HasDefaultValueSql("((0))").HasSentinel(0m);
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.AlternateTravelToHours).HasColumnName("alt_travel_to_hrs").HasColumnType("decimal(7,2)").HasPrecision(7, 2).HasDefaultValueSql("((0))").HasSentinel(0m);
        builder.Property(e => e.OvertimeHours).HasColumnName("ot_hrs").HasColumnType("decimal(7,2)").HasPrecision(7, 2).HasDefaultValueSql("((0))").HasSentinel(0m);
    }
}
