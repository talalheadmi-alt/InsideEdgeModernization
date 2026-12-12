using Acuative.InsideEdge.Domain.Setup.Products;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Products.Configurations;

internal sealed class ProdMktValFactorConfiguration : IEntityTypeConfiguration<ProdMktValFactor>
{
    public void Configure(EntityTypeBuilder<ProdMktValFactor> builder)
    {
        builder.ToTable("prod_mkt_val_factor", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.TermYear);

        builder.Property(e => e.TermYear).HasColumnName("term_year").HasColumnType("smallint").ValueGeneratedNever();
        builder.Property(e => e.Rate).HasColumnName("rate").HasColumnType("decimal(11,4)").HasPrecision(11, 4);
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
