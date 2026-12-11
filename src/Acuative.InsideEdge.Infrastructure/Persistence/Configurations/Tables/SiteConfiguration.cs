using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class SiteConfiguration : IEntityTypeConfiguration<Site>
{
    public void Configure(EntityTypeBuilder<Site> builder)
    {
        builder.ToTable("site", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
            table.HasTrigger("tr_u_site_history");
        });
        builder.HasKey(e => e.SiteId);

        builder.Property(e => e.SiteId).HasColumnName("site_id").HasColumnType("int").ValueGeneratedOnAdd();
        builder.Property(e => e.SiteName).HasColumnName("site_name").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false).IsRequired();
        builder.Property(e => e.SiteAddress1).HasColumnName("site_addr_1").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.SiteAddress2).HasColumnName("site_addr_2").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.SiteCity).HasColumnName("site_city").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.SiteState).HasColumnName("site_state").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.SiteZip).HasColumnName("site_zip").HasColumnType("char(9)").HasMaxLength(9).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.SitePhoneNumber).HasColumnName("site_phone_num").HasColumnType("char(20)").HasMaxLength(20).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.SitePhoneExtension).HasColumnName("site_phone_ext").HasColumnType("char(10)").HasMaxLength(10).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.SiteCountry).HasColumnName("site_country").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.StoreNumber).HasColumnName("store_num").HasColumnType("char(15)").HasMaxLength(15).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.Zone).HasColumnName("zone").HasColumnType("smallint");
        builder.Property(e => e.EnteredBy).HasColumnName("entered_by").HasColumnType("int");
        builder.Property(e => e.StatusCode).HasColumnName("status_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('N')");
        builder.Property(e => e.StatusTypeIndicator).HasColumnName("status_type_ind").HasColumnType("char(5)").HasMaxLength(5).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('SITE')");
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.ActiveIndicator).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('Y')");
        builder.Property(e => e.DispatchZone).HasColumnName("dispatch_zone").HasColumnType("smallint");
        builder.Property(e => e.SiteTypeCode).HasColumnName("site_type_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('STE')");
        builder.Property(e => e.SiteBusinessId).HasColumnName("site_business_id").HasColumnType("int");
        builder.Property(e => e.SiteLockedIndicator).HasColumnName("site_locked_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('N')");
        builder.Property(e => e.Nickname).HasColumnName("nickname").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.CustomerSiteCode).HasColumnName("cust_site_cd").HasColumnType("varchar(20)").HasMaxLength(20).IsUnicode(false);
        builder.Property(e => e.Notes).HasColumnName("notes").HasColumnType("varchar(max)").IsUnicode(false);
        builder.Property(e => e.Latitude).HasColumnName("latitude").HasColumnType("decimal(9,6)").HasPrecision(9, 6);
        builder.Property(e => e.Longitude).HasColumnName("longitude").HasColumnType("decimal(9,6)").HasPrecision(9, 6);
        builder.Property(e => e.GeocodeSource).HasColumnName("geocode_source").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.GeocodeComments).HasColumnName("geocode_comments").HasColumnType("varchar(255)").HasMaxLength(255).IsUnicode(false);
        builder.Property(e => e.CaCondition).HasColumnName("ca_condition").HasColumnType("varchar(15)").HasMaxLength(15).IsUnicode(false).IsRequired().HasDefaultValueSql("('Normal')");
        builder.Property(e => e.CreatedDateTime).HasColumnName("created_dt").HasColumnType("datetime2").HasDefaultValueSql("(getdate())");
        builder.Property(e => e.ConditionUpdateDateTime).HasColumnName("condition_update_dt").HasColumnType("datetime");
        builder.Property(e => e.HealthMap).HasColumnName("health_map").HasColumnType("bit").HasDefaultValueSql("((1))").HasSentinel(true);
        builder.Property(e => e.FilterGroup).HasColumnName("filter_group").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.ClientUserId).HasColumnName("client_uid").HasColumnType("varchar(28)").HasMaxLength(28).IsUnicode(false);
        builder.Property(e => e.ClientId).HasColumnName("client_id").HasColumnType("int");
        builder.Property(e => e.ContractCode).HasColumnName("contract_cd").HasColumnType("varchar(18)").HasMaxLength(18).IsUnicode(false);
        builder.Property(e => e.LocationCode).HasColumnName("location_cd").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.IncidentEmails).HasColumnName("incident_emails").HasColumnType("varchar(200)").HasMaxLength(200).IsUnicode(false);
        builder.Property(e => e.UseIncidentEmailsForNoi).HasColumnName("use_incident_emails_for_noi").HasColumnType("bit").HasDefaultValueSql("((0))").HasSentinel(false);
        builder.Property(e => e.NoiEnabled).HasColumnName("noi_enabled").HasColumnType("bit").HasDefaultValueSql("((1))").HasSentinel(true);
        builder.Property(e => e.ChwSync).HasColumnName("chw_sync").HasColumnType("bit").HasDefaultValueSql("((0))").HasSentinel(false);
        builder.Property(e => e.FullAddress).HasColumnName("full_address").HasColumnType("varchar(253)").HasMaxLength(253).IsUnicode(false).HasComputedColumnSql("(rtrim((((isnull([site_addr_1],'')+case when [site_addr_2] IS NOT NULL AND [site_addr_2]<>'' then ' '+[site_addr_2] else '' end)+case when [site_city] IS NOT NULL AND [site_city]<>'' then ', '+[site_city] else '' end)+case when [site_state] IS NOT NULL AND [site_state]<>'' then ', '+[site_state] else '' end)+case when [site_zip] IS NOT NULL AND [site_zip]<>'' then ' '+[site_zip] else '' end))");
        builder.Property(e => e.StatusDateTime).HasColumnName("status_dt").HasColumnType("datetime2(0)").HasDefaultValueSql("(getdate())");
    }
}
