using Acuative.InsideEdge.Domain.Setup.Products;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Products.Configurations;

internal sealed class ProdClassConfiguration : IEntityTypeConfiguration<ProdClass>
{
    public void Configure(EntityTypeBuilder<ProdClass> builder)
    {
        builder.ToTable("prod_class", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.ProdClassCd);

        builder.Property(e => e.ProdClassCd).HasColumnName("prod_class_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.ProdSkillLevel).HasColumnName("prod_skill_level").HasColumnType("smallint");
        builder.Property(e => e.ProdClassDesc).HasColumnName("prod_class_desc").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.CiTypeDesc).HasColumnName("ci_type_desc").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
    }
}
