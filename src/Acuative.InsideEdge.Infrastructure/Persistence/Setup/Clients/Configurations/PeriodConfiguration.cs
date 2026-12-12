using Acuative.InsideEdge.Domain.Setup.Clients;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Clients.Configurations;

internal sealed class PeriodConfiguration : IEntityTypeConfiguration<Period>
{
    public void Configure(EntityTypeBuilder<Period> builder)
    {
        builder.ToTable("period", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => new { e.PeriodMo, e.PeriodYr });

        builder.Property(e => e.PeriodMo).HasColumnName("period_mo").HasColumnType("decimal(2,0)").HasPrecision(2, 0).ValueGeneratedNever();
        builder.Property(e => e.PeriodYr).HasColumnName("period_yr").HasColumnType("decimal(4,0)").HasPrecision(4, 0).ValueGeneratedNever();
        builder.Property(e => e.StartDt).HasColumnName("start_dt").HasColumnType("smalldatetime");
        builder.Property(e => e.EndDt).HasColumnName("end_dt").HasColumnType("smalldatetime");
        builder.Property(e => e.ClosedInd).HasColumnName("closed_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
