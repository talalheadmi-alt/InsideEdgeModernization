using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class SiteClientConfiguration : IEntityTypeConfiguration<SiteClient>
{
    public void Configure(EntityTypeBuilder<SiteClient> builder)
    {
        builder.ToTable("site_client", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => new { e.ClientUserId, e.SiteId });

        builder.Property(e => e.SiteId).HasColumnName("site_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.ClientUserId).HasColumnName("client_uid").HasColumnType("varchar(40)").HasMaxLength(40).IsUnicode(false).IsRequired().ValueGeneratedNever();
        builder.Property(e => e.StoreNumber).HasColumnName("store_num").HasColumnType("char(15)").HasMaxLength(15).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.CustomerSiteCode).HasColumnName("cust_site_cd").HasColumnType("varchar(20)").HasMaxLength(20).IsUnicode(false);
        builder.Property(e => e.CaLocationCode).HasColumnName("ca_location_cd").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.ActiveIndicator).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('Y')");
        builder.Property(e => e.IncidentEmails).HasColumnName("incident_emails").HasColumnType("varchar(200)").HasMaxLength(200).IsUnicode(false);
        builder.Property(e => e.ChwSync).HasColumnName("chw_sync").HasColumnType("bit").HasDefaultValueSql("((0))").HasSentinel(false);
        builder.Property(e => e.SiteLocalDateTime).HasColumnName("site_local_dt").HasColumnType("datetime2");
        builder.Property(e => e.UseIncidentEmailsForNoi).HasColumnName("use_incident_emails_for_noi").HasColumnType("bit").HasDefaultValueSql("((0))").HasSentinel(false);
        builder.Property(e => e.NoiEnabled).HasColumnName("noi_enabled").HasColumnType("bit").HasDefaultValueSql("((1))").HasSentinel(true);
    }
}
