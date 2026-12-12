using Acuative.InsideEdge.Domain.Setup.Sites;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Sites.Configurations;

/// <summary>Legacy dbo.client_site_status (shared with the WinForms application; never migrated).</summary>
internal sealed class ClientSiteStatusConfiguration : IEntityTypeConfiguration<ClientSiteStatus>
{
    public void Configure(EntityTypeBuilder<ClientSiteStatus> builder)
    {
        builder.ToTable("client_site_status", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => new { e.ClientId, e.ClientUid, e.StatusCd, e.StatusTypeInd });

        builder.Property(e => e.ClientId).HasColumnName("client_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.ClientUid).HasColumnName("client_uid").HasColumnType("varchar(28)").HasMaxLength(28).IsUnicode(false).ValueGeneratedNever();
        builder.Property(e => e.StatusCd).HasColumnName("status_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.StatusTypeInd).HasColumnName("status_type_ind").HasColumnType("char(5)").HasMaxLength(5).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.DefaultInd).HasColumnName("default_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
    }
}

/// <summary>Legacy dbo.client_site_type (shared with the WinForms application; never migrated).</summary>
internal sealed class ClientSiteTypeConfiguration : IEntityTypeConfiguration<ClientSiteType>
{
    public void Configure(EntityTypeBuilder<ClientSiteType> builder)
    {
        builder.ToTable("client_site_type", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => new { e.ClientId, e.ClientUid, e.SiteTypeCd });

        builder.Property(e => e.ClientId).HasColumnName("client_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.ClientUid).HasColumnName("client_uid").HasColumnType("varchar(28)").HasMaxLength(28).IsUnicode(false).ValueGeneratedNever();
        builder.Property(e => e.SiteTypeCd).HasColumnName("site_type_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.DefaultInd).HasColumnName("default_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
    }
}
