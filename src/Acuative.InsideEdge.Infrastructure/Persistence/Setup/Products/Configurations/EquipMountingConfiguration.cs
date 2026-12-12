using Acuative.InsideEdge.Domain.Setup.Products;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Products.Configurations;

internal sealed class EquipMountingConfiguration : IEntityTypeConfiguration<EquipMounting>
{
    public void Configure(EntityTypeBuilder<EquipMounting> builder)
    {
        builder.ToTable("equip_mounting", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.EquipMountingCd);

        builder.Property(e => e.EquipMountingCd).HasColumnName("equip_mounting_cd").HasColumnType("char(10)").HasMaxLength(10).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.EquipMountingDesc).HasColumnName("equip_mounting_desc").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
