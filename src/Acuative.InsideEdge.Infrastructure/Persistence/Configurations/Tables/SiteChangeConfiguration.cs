using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class SiteChangeConfiguration : IEntityTypeConfiguration<SiteChange>
{
    public void Configure(EntityTypeBuilder<SiteChange> builder)
    {
        builder.ToTable("site_chg", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => new { e.SiteId, e.LastChangedDateTime });

        builder.Property(e => e.SiteId).HasColumnName("site_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.LastChangedDateTime).HasColumnName("last_changed_dt").HasColumnType("datetime").ValueGeneratedNever();
        builder.Property(e => e.OldSiteName).HasColumnName("old_site_name").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.NewSiteName).HasColumnName("new_site_name").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.OldSiteAddress1).HasColumnName("old_site_addr_1").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.NewSiteAddress1).HasColumnName("new_site_addr_1").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.OldSiteCity).HasColumnName("old_site_city").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.NewSiteCity).HasColumnName("new_site_city").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.OldSiteState).HasColumnName("old_site_state").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.NewSiteState).HasColumnName("new_site_state").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.OldSiteZip).HasColumnName("old_site_zip").HasColumnType("char(9)").HasMaxLength(9).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.NewSiteZip).HasColumnName("new_site_zip").HasColumnType("char(9)").HasMaxLength(9).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.OldStoreNumber).HasColumnName("old_store_num").HasColumnType("char(15)").HasMaxLength(15).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.NewStoreNumber).HasColumnName("new_store_num").HasColumnType("char(15)").HasMaxLength(15).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.OldSitePhoneNumber).HasColumnName("old_site_phone_num").HasColumnType("char(20)").HasMaxLength(20).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.NewSitePhoneNumber).HasColumnName("new_site_phone_num").HasColumnType("char(20)").HasMaxLength(20).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.OldSiteCountry).HasColumnName("old_site_country").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.NewSiteCountry).HasColumnName("new_site_country").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.OldStatusCode).HasColumnName("old_status_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.NewStatusCode).HasColumnName("new_status_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ReasonCode).HasColumnName("reason_cd").HasColumnType("char(8)").HasMaxLength(8).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ReasonCodeType).HasColumnName("reason_cd_type").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.Comments).HasColumnName("comments").HasColumnType("varchar(500)").HasMaxLength(500).IsUnicode(false);
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.MergedToSiteId).HasColumnName("merged_to_site_id").HasColumnType("int");
        builder.Property(e => e.OldActiveIndicator).HasColumnName("old_active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().HasDefaultValueSql("('Y')");
        builder.Property(e => e.NewActiveIndicator).HasColumnName("new_active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().HasDefaultValueSql("('Y')");
    }
}
