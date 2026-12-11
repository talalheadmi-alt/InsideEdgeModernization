using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class EmployeeQuotaSetupConfiguration : IEntityTypeConfiguration<EmployeeQuotaSetup>
{
    public void Configure(EntityTypeBuilder<EmployeeQuotaSetup> builder)
    {
        builder.ToTable("emp_quota_setup", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => new { e.EffectiveDate, e.EmployeeId });

        // smalldatetime in the database, mapped as datetime: the value goes as a datetime parameter like the legacy statements,
        // so the server rounds an inserted date to the minute and a delete key with seconds matches no row.
        builder.Property(e => e.EffectiveDate).HasColumnName("effective_dt").HasColumnType("datetime").ValueGeneratedNever();
        builder.Property(e => e.EmployeeId).HasColumnName("emp_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.QuotaAmount).HasColumnName("quota_amt").HasColumnType("decimal(13,2)").HasPrecision(13, 2);
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.ServiceOldClientMultiplier).HasColumnName("service_old_client_mult").HasColumnType("decimal(6,2)").HasPrecision(6, 2).HasDefaultValueSql("((1))").HasSentinel(1m);
        builder.Property(e => e.ServiceGrowthMultiplier).HasColumnName("service_growth_mult").HasColumnType("decimal(6,2)").HasPrecision(6, 2).HasDefaultValueSql("((1.25))").HasSentinel(1.25m);
        builder.Property(e => e.ServiceNewClientMultiplier).HasColumnName("service_new_client_mult").HasColumnType("decimal(6,2)").HasPrecision(6, 2).HasDefaultValueSql("((1.5))").HasSentinel(1.5m);
        builder.Property(e => e.MaintenanceVnetMultiplier).HasColumnName("maint_vnet_mult").HasColumnType("decimal(6,2)").HasPrecision(6, 2).HasDefaultValueSql("((1))").HasSentinel(1m);
        builder.Property(e => e.MaintenanceVnetPlusMultiplier).HasColumnName("maint_vnet_plus_mult").HasColumnType("decimal(6,2)").HasPrecision(6, 2).HasDefaultValueSql("((0.65))").HasSentinel(0.65m);
        builder.Property(e => e.MaintenanceOldClientMultiplier).HasColumnName("maint_old_client_mult").HasColumnType("decimal(6,2)").HasPrecision(6, 2).HasDefaultValueSql("((0.5))").HasSentinel(0.5m);
        builder.Property(e => e.MaintenanceGrowthMultiplier).HasColumnName("maint_growth_mult").HasColumnType("decimal(6,2)").HasPrecision(6, 2).HasDefaultValueSql("((1.5))").HasSentinel(1.5m);
        builder.Property(e => e.MaintenanceNewClientMultiplier).HasColumnName("maint_new_client_mult").HasColumnType("decimal(6,2)").HasPrecision(6, 2).HasDefaultValueSql("((2))").HasSentinel(2m);
    }
}
