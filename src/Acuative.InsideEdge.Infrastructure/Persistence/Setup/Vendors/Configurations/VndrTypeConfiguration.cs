using Acuative.InsideEdge.Domain.Setup.Vendors;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Vendors.Configurations;

internal sealed class VndrTypeConfiguration : IEntityTypeConfiguration<VndrType>
{
    public void Configure(EntityTypeBuilder<VndrType> builder)
    {
        builder.ToTable("vndr_type", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.VndrTypeCd);

        builder.Property(e => e.VndrTypeCd).HasColumnName("vndr_type_cd").HasColumnType("char(2)").HasMaxLength(2).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.VndrTypeDesc).HasColumnName("vndr_type_desc").HasColumnType("varchar(20)").HasMaxLength(20).IsUnicode(false);
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
