using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class QuotaProductMarginConfiguration : IEntityTypeConfiguration<QuotaProductMargin>
{
    public void Configure(EntityTypeBuilder<QuotaProductMargin> builder)
    {
        builder.ToTable("quota_prod_margin_pct", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => e.MarginIndicator);

        builder.Property(e => e.MarginIndicator).HasColumnName("margin_ind").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.MarginPercent).HasColumnName("margin_pct").HasColumnType("decimal(10,2)").HasPrecision(10, 2);
        builder.Property(e => e.QuotaRetirementPercent).HasColumnName("quota_retirement_pct").HasColumnType("decimal(10,2)").HasPrecision(10, 2);
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
