using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class ProductWarehouseConfiguration : IEntityTypeConfiguration<ProductWarehouse>
{
    public void Configure(EntityTypeBuilder<ProductWarehouse> builder)
    {
        builder.ToTable("prod_whse", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
            table.HasTrigger("tr_d_Sched360ChgTransProdWhse");
            table.HasTrigger("tr_i_Sched360ChgTransProdWhse");
            table.HasTrigger("tr_u_ProdWhse");
            table.HasTrigger("tr_u_Sched360ChgTransProdWhse");
        });
        builder.HasKey(e => new { e.WarehouseId, e.ProductId, e.ManufacturerId, e.ClientId, e.ContractCode });

        builder.Property(e => e.WarehouseId).HasColumnName("whse_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.ProductId).HasColumnName("product_id").HasColumnType("varchar(36)").HasMaxLength(36).IsUnicode(false).IsRequired().ValueGeneratedNever();
        builder.Property(e => e.ManufacturerId).HasColumnName("manuf_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.ClientId).HasColumnName("client_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.ContractCode).HasColumnName("contract_cd").HasColumnType("varchar(18)").HasMaxLength(18).IsUnicode(false).IsRequired().ValueGeneratedNever();
        builder.Property(e => e.ClientOwnedIndicator).HasColumnName("client_owned_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.QuantityGn).HasColumnName("qty_gn").HasColumnType("int").HasDefaultValueSql("((0))").HasSentinel(0);
        builder.Property(e => e.QuantityBn).HasColumnName("qty_bn").HasColumnType("int").HasDefaultValueSql("((0))").HasSentinel(0);
        builder.Property(e => e.QuantityGs).HasColumnName("qty_gs").HasColumnType("int").HasDefaultValueSql("((0))").HasSentinel(0);
        builder.Property(e => e.QuantityBs).HasColumnName("qty_bs").HasColumnType("int").HasDefaultValueSql("((0))").HasSentinel(0);
        builder.Property(e => e.QuantityGr).HasColumnName("qty_gr").HasColumnType("int").HasDefaultValueSql("((0))").HasSentinel(0);
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.UnitCostGn).HasColumnName("unit_cost_gn").HasColumnType("decimal(9,2)").HasPrecision(9, 2).HasDefaultValueSql("((0))").HasSentinel(0m);
        builder.Property(e => e.UnitCostBn).HasColumnName("unit_cost_bn").HasColumnType("decimal(9,2)").HasPrecision(9, 2).HasDefaultValueSql("((0))").HasSentinel(0m);
        builder.Property(e => e.UnitCostGs).HasColumnName("unit_cost_gs").HasColumnType("decimal(9,2)").HasPrecision(9, 2).HasDefaultValueSql("((0))").HasSentinel(0m);
        builder.Property(e => e.UnitCostBs).HasColumnName("unit_cost_bs").HasColumnType("decimal(9,2)").HasPrecision(9, 2).HasDefaultValueSql("((0))").HasSentinel(0m);
        builder.Property(e => e.UnitCostGr).HasColumnName("unit_cost_gr").HasColumnType("decimal(9,2)").HasPrecision(9, 2).HasDefaultValueSql("((0))").HasSentinel(0m);
    }
}
