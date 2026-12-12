using Acuative.InsideEdge.Domain.Setup.Telecom;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Telecom.Configurations;

internal sealed class CarrierPicCdConfiguration : IEntityTypeConfiguration<CarrierPicCd>
{
    public void Configure(EntityTypeBuilder<CarrierPicCd> builder)
    {
        builder.ToTable("carrier_pic_cd", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => new { e.CarrierId, e.PicCd });

        builder.Property(e => e.CarrierId).HasColumnName("carrier_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.PicCd).HasColumnName("pic_cd").HasColumnType("char(7)").HasMaxLength(7).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.PicCdDesc).HasColumnName("pic_cd_desc").HasColumnType("varchar(25)").HasMaxLength(25).IsUnicode(false);
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
