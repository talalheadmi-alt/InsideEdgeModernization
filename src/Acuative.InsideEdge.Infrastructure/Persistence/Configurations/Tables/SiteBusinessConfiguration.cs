using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class SiteBusinessConfiguration : IEntityTypeConfiguration<SiteBusiness>
{
    public void Configure(EntityTypeBuilder<SiteBusiness> builder)
    {
        builder.ToTable("site_business", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => e.SiteBusinessId);

        builder.Property(e => e.SiteBusinessId).HasColumnName("site_business_id").HasColumnType("int").ValueGeneratedOnAdd();
        builder.Property(e => e.SiteBusinessDescription).HasColumnName("site_business_desc").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false).IsRequired();
        builder.Property(e => e.ActiveIndicator).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('Y')");
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
