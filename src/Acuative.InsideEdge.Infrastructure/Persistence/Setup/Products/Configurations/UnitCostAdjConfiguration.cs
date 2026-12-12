using Acuative.InsideEdge.Domain.Setup.Products;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Products.Configurations;

internal sealed class UnitCostAdjConfiguration : IEntityTypeConfiguration<UnitCostAdj>
{
    public void Configure(EntityTypeBuilder<UnitCostAdj> builder)
    {
        builder.ToTable("unit_cost_adj", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.UnitCostAdjCd);

        builder.Property(e => e.UnitCostAdjCd).HasColumnName("unit_cost_adj_cd").HasColumnType("tinyint").ValueGeneratedNever();
        builder.Property(e => e.UnitCostAdjDesc).HasColumnName("unit_cost_adj_desc").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
