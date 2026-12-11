using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class ClientContractLaborRateConfiguration : IEntityTypeConfiguration<ClientContractLaborRate>
{
    public void Configure(EntityTypeBuilder<ClientContractLaborRate> builder)
    {
        builder.ToTable("cc_labor_rates", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => new { e.DayId, e.HourId, e.ClientId, e.ContractCode });

        builder.Property(e => e.DayId).HasColumnName("day_id").HasColumnType("tinyint").ValueGeneratedNever();
        builder.Property(e => e.HourId).HasColumnName("hour_id").HasColumnType("tinyint").ValueGeneratedNever();
        builder.Property(e => e.ClientId).HasColumnName("client_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.ContractCode).HasColumnName("contract_cd").HasColumnType("varchar(18)").HasMaxLength(18).IsUnicode(false).IsRequired().ValueGeneratedNever();
        builder.Property(e => e.StraightTimeRate).HasColumnName("straight_time_rate").HasColumnType("decimal(5,2)").HasPrecision(5, 2).HasDefaultValueSql("((0))").HasSentinel(0m);
        builder.Property(e => e.MinimumBillingHours).HasColumnName("minimum_billing_hours").HasColumnType("decimal(5,2)").HasPrecision(5, 2).HasDefaultValueSql("((0))").HasSentinel(0m);
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
