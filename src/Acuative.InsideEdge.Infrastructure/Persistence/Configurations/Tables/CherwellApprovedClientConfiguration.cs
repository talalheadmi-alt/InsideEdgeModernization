using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class CherwellApprovedClientConfiguration : IEntityTypeConfiguration<CherwellApprovedClient>
{
    public void Configure(EntityTypeBuilder<CherwellApprovedClient> builder)
    {
        builder.ToTable("chw_approved_clients", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => e.RecordId);

        builder.Property(e => e.RecordId).HasColumnName("rec_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.ClientUserId).HasColumnName("client_uid").HasColumnType("varchar(28)").HasMaxLength(28).IsUnicode(false).IsRequired();
        builder.Property(e => e.ClientId).HasColumnName("client_id").HasColumnType("int");
        builder.Property(e => e.ContractCode).HasColumnName("contract_cd").HasColumnType("varchar(18)").HasMaxLength(18).IsUnicode(false);
        builder.Property(e => e.ClientName).HasColumnName("client_name").HasColumnType("varchar(30)").HasMaxLength(30).IsUnicode(false);
        builder.Property(e => e.CaLandscapeId).HasColumnName("ca_landscape_id").HasColumnType("varchar(20)").HasMaxLength(20).IsUnicode(false);
        builder.Property(e => e.CaLandscapeName).HasColumnName("ca_landscape_name").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.CaDeviceSync).HasColumnName("ca_device_sync").HasColumnType("bit").HasDefaultValueSql("((0))").HasSentinel(false);
        builder.Property(e => e.CaModuleSync).HasColumnName("ca_module_sync").HasColumnType("bit").HasDefaultValueSql("((1))").HasSentinel(true);
        builder.Property(e => e.CaSiteHealthSync).HasColumnName("ca_site_health_sync").HasColumnType("bit").HasDefaultValueSql("((0))").HasSentinel(false);
        builder.Property(e => e.LocationPrefix).HasColumnName("location_prefix").HasColumnType("varchar(5)").HasMaxLength(5).IsUnicode(false).IsRequired();
        builder.Property(e => e.ActiveIndicator).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.FismaSyncGroup).HasColumnName("fisma_sync_group").HasColumnType("varchar(40)").HasMaxLength(40).IsUnicode(false);
        builder.Property(e => e.ChwSync).HasColumnName("chw_sync").HasColumnType("bit").HasDefaultValueSql("((1))").HasSentinel(true);
        builder.Property(e => e.CreatedDateTime).HasColumnName("created_dt").HasColumnType("datetime2").HasDefaultValueSql("(getdate())");
        builder.Property(e => e.CaLocationLevel).HasColumnName("ca_location_level").HasColumnType("int");
        builder.Property(e => e.NoiEnabledDefault).HasColumnName("noi_enabled_default").HasColumnType("bit").HasDefaultValueSql("((1))").HasSentinel(true);
        builder.Property(e => e.PrimaryLogoUrl).HasColumnName("primary_logo_url").HasColumnType("varchar(300)").HasMaxLength(300).IsUnicode(false);
        builder.Property(e => e.SecondaryLogoUrl).HasColumnName("secondary_logo_url").HasColumnType("varchar(300)").HasMaxLength(300).IsUnicode(false);
        builder.Property(e => e.ShowInClientPortal).HasColumnName("show_in_client_portal").HasColumnType("bit").HasDefaultValueSql("((1))").HasSentinel(true);
        builder.Property(e => e.CanSubmitServiceRequests).HasColumnName("can_submit_service_requests").HasColumnType("bit").HasDefaultValueSql("((0))").HasSentinel(false);
        builder.Property(e => e.ShowAcuativeLogo).HasColumnName("show_acuative_logo").HasColumnType("bit").HasDefaultValueSql("((1))").HasSentinel(true);
        builder.Property(e => e.ShowInCircuitsPortal).HasColumnName("show_in_circuits_portal").HasColumnType("bit").HasDefaultValueSql("((0))").HasSentinel(false);
        builder.Property(e => e.SitesByClient).HasColumnName("sites_by_client").HasColumnType("bit").HasDefaultValueSql("((0))").HasSentinel(false);
        builder.Property(e => e.Notes).HasColumnName("notes").HasColumnType("varchar(200)").HasMaxLength(200).IsUnicode(false);
        builder.Property(e => e.SiteLabel).HasColumnName("site_label").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false).IsRequired().HasDefaultValueSql("('Site')");
        builder.Property(e => e.ChangeApprovalRequired).HasColumnName("change_approval_required").HasColumnType("bit").HasDefaultValueSql("((0))").HasSentinel(false);
        builder.Property(e => e.CircuitSync).HasColumnName("circuit_sync").HasColumnType("bit").HasDefaultValueSql("((0))").HasSentinel(false);
        builder.Property(e => e.FismaSync).HasColumnName("fisma_sync").HasColumnType("bit").HasDefaultValueSql("((0))").HasSentinel(false);
        builder.Property(e => e.ShowBillingData).HasColumnName("show_billing_data").HasColumnType("bit").HasDefaultValueSql("((0))").HasSentinel(false);
        builder.Property(e => e.FilesharePath).HasColumnName("fileshare_path").HasColumnType("varchar(500)").HasMaxLength(500).IsUnicode(false);
        builder.Property(e => e.FileUploadsEnabled).HasColumnName("file_uploads_enabled").HasColumnType("bit");
        builder.Property(e => e.ChangeOwner).HasColumnName("change_owner").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
    }
}
