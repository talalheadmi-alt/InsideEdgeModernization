using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class TaxCodeTypeConfiguration : IEntityTypeConfiguration<TaxCodeType>
{
    public void Configure(EntityTypeBuilder<TaxCodeType> builder)
    {
        builder.ToTable("tax_code_type", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => e.Code);

        builder.Property(e => e.Code).HasColumnName("tax_cd_type").HasColumnType("varchar(20)").HasMaxLength(20).IsUnicode(false).IsRequired().ValueGeneratedNever();
        builder.Property(e => e.TaxCodeTypeCategory).HasColumnName("tax_cd_type_cat").HasColumnType("char(2)").HasMaxLength(2).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.TaxCodeTypeDescription).HasColumnName("tax_cd_type_desc").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime").HasDefaultValueSql("(getdate())");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
