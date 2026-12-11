using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class EmployeeQuotaPercentageConfiguration : IEntityTypeConfiguration<EmployeeQuotaPercentage>
{
    public void Configure(EntityTypeBuilder<EmployeeQuotaPercentage> builder)
    {
        builder.ToTable("emp_quota_percentages", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => new { e.MinimumPercentValue, e.MaximumPercentValue, e.DollarPerPercentagePoint, e.EmployeeId });

        builder.Property(e => e.MinimumPercentValue).HasColumnName("min_pct_value").HasColumnType("decimal(10,2)").HasPrecision(10, 2).ValueGeneratedNever();
        builder.Property(e => e.MaximumPercentValue).HasColumnName("max_pct_value").HasColumnType("decimal(10,2)").HasPrecision(10, 2).ValueGeneratedNever();
        builder.Property(e => e.DollarPerPercentagePoint).HasColumnName("dollar_per_percentage_point").HasColumnType("decimal(10,2)").HasPrecision(10, 2).ValueGeneratedNever();
        builder.Property(e => e.EmployeeId).HasColumnName("emp_id").HasColumnType("int").ValueGeneratedNever();
        // smalldatetime in the database, mapped as datetime: the value goes as a datetime parameter like the legacy statements,
        // so the server rounds an inserted date to the minute and a delete key with seconds matches no row.
        builder.Property(e => e.EffectiveDate).HasColumnName("effective_dt").HasColumnType("datetime");
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
