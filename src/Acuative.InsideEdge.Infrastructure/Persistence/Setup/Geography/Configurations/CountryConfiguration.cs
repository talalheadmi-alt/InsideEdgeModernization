using Acuative.InsideEdge.Domain.Setup.Geography;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Geography.Configurations;

internal sealed class CountryConfiguration : IEntityTypeConfiguration<Country>
{
    public void Configure(EntityTypeBuilder<Country> builder)
    {
        builder.ToTable("country", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.CountryCode);

        builder.Property(e => e.CountryCode).HasColumnName("country").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.CountryName).HasColumnName("country_name").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ZipMask).HasColumnName("zip_mask").HasColumnType("varchar(20)").HasMaxLength(20).IsUnicode(false);
        builder.Property(e => e.PhoneMask).HasColumnName("phone_mask").HasColumnType("varchar(20)").HasMaxLength(20).IsUnicode(false);
        builder.Property(e => e.UsTerritoryInd).HasColumnName("us_territory_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.PhoneLen).HasColumnName("phone_len").HasColumnType("bigint").HasComputedColumnSql(@"(isnull(len([dbo].[fc_regex_replace]([phone_mask],'[^09#]','')),(0)))");
        builder.Property(e => e.StateReqInd).HasColumnName("state_req_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.PhoneCode).HasColumnName("phone_code").HasColumnType("varchar(10)").HasMaxLength(10).IsUnicode(false);
        builder.Property(e => e.RegionCd).HasColumnName("region_cd").HasColumnType("varchar(5)").HasMaxLength(5).IsUnicode(false);
    }
}
