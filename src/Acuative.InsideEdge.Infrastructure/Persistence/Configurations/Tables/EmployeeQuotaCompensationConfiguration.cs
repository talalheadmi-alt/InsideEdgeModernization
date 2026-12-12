using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class EmployeeQuotaCompensationConfiguration : IEntityTypeConfiguration<EmployeeQuotaCompensation>
{
    public void Configure(EntityTypeBuilder<EmployeeQuotaCompensation> builder)
    {
        builder.ToTable("emp_quota_comp", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => new { e.PeriodMonth, e.PeriodYear, e.EmployeeId });

        builder.Property(e => e.PeriodMonth).HasColumnName("period_mo").HasColumnType("decimal(2,0)").HasPrecision(2, 0).ValueGeneratedNever();
        builder.Property(e => e.PeriodYear).HasColumnName("period_yr").HasColumnType("decimal(4,0)").HasPrecision(4, 0).ValueGeneratedNever();
        builder.Property(e => e.EmployeeId).HasColumnName("emp_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.ProductRevenue).HasColumnName("prod_revenue").HasColumnType("decimal(15,2)").HasPrecision(15, 2);
        builder.Property(e => e.ProductQuotaValue).HasColumnName("prod_quota_value").HasColumnType("decimal(15,2)").HasPrecision(15, 2);
        builder.Property(e => e.ServiceRevenue).HasColumnName("service_revenue").HasColumnType("decimal(15,2)").HasPrecision(15, 2);
        builder.Property(e => e.ContractRevenue).HasColumnName("contract_revenue").HasColumnType("decimal(15,2)").HasPrecision(15, 2);
        builder.Property(e => e.CommissionEarned).HasColumnName("commission_earned").HasColumnType("decimal(10,2)").HasPrecision(10, 2);
        builder.Property(e => e.ProductQuotaValueAdjustment).HasColumnName("prod_quota_value_adj").HasColumnType("decimal(10,2)").HasPrecision(10, 2);
        builder.Property(e => e.ServiceRevenueAdjustment).HasColumnName("service_revenue_adj").HasColumnType("decimal(10,2)").HasPrecision(10, 2);
        builder.Property(e => e.ContractRevenueAdjustment).HasColumnName("contract_revenue_adj").HasColumnType("decimal(10,2)").HasPrecision(10, 2);
        builder.Property(e => e.PrintIndicator).HasColumnName("print_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.AdjustmentComments).HasColumnName("adjustment_comments").HasColumnType("varchar(255)").HasMaxLength(255).IsUnicode(false);
        builder.Property(e => e.PrintDate).HasColumnName("print_dt").HasColumnType("smalldatetime");
        builder.Property(e => e.CommissionLockedIndicator).HasColumnName("comm_locked_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.SmartNetRevenue).HasColumnName("smartnet_revenue").HasColumnType("decimal(15,2)").HasPrecision(15, 2);
        builder.Property(e => e.SmartNetCost).HasColumnName("smartnet_cost").HasColumnType("decimal(15,2)").HasPrecision(15, 2);
        builder.Property(e => e.ProductCost).HasColumnName("prod_cost").HasColumnType("decimal(15,2)").HasPrecision(15, 2);
    }
}
