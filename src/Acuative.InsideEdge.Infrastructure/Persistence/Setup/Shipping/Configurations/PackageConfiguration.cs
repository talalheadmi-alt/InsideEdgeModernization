using Acuative.InsideEdge.Domain.Setup.Shipping;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Shipping.Configurations;

internal sealed class PackageConfiguration : IEntityTypeConfiguration<Package>
{
    public void Configure(EntityTypeBuilder<Package> builder)
    {
        builder.ToTable("package", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.PackageCd);

        builder.Property(e => e.PackageCd).HasColumnName("package_cd").HasColumnType("char(18)").HasMaxLength(18).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.PackageDesc).HasColumnName("package_desc").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.MfgListPrice).HasColumnName("mfg_list_price").HasColumnType("decimal(13,2)").HasPrecision(13, 2);
        builder.Property(e => e.SalePrice).HasColumnName("sale_price").HasColumnType("decimal(13,2)").HasPrecision(13, 2);
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.Comments).HasColumnName("comments").HasColumnType("varchar(255)").HasMaxLength(255).IsUnicode(false);
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
