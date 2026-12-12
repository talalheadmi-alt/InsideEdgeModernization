using Acuative.InsideEdge.Domain.Setup.Payroll;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Payroll.Configurations;

internal sealed class PayrollScheduleConfiguration : IEntityTypeConfiguration<PayrollSchedule>
{
    public void Configure(EntityTypeBuilder<PayrollSchedule> builder)
    {
        builder.ToTable("payroll_schedule", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => new { e.StartDt, e.EndDt });

        builder.Property(e => e.StartDt).HasColumnName("start_dt").HasColumnType("smalldatetime").ValueGeneratedNever();
        builder.Property(e => e.EndDt).HasColumnName("end_dt").HasColumnType("smalldatetime").ValueGeneratedNever();
        builder.Property(e => e.PayDt).HasColumnName("pay_dt").HasColumnType("smalldatetime");
        builder.Property(e => e.PayrollNum).HasColumnName("payroll_num").HasColumnType("tinyint");
        builder.Property(e => e.W2Year).HasColumnName("w2_year").HasColumnType("smallint");
        builder.Property(e => e.ClosedInd).HasColumnName("closed_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
