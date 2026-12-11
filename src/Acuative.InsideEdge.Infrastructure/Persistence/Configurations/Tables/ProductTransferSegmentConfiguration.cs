using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class ProductTransferSegmentConfiguration : IEntityTypeConfiguration<ProductTransferSegment>
{
    public void Configure(EntityTypeBuilder<ProductTransferSegment> builder)
    {
        builder.ToTable("prod_xfer_seg", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => new { e.ProductTransferNumber, e.ProductId, e.ManufacturerId, e.LineItemNumber });

        builder.Property(e => e.ProductTransferNumber).HasColumnName("prod_xfer_num").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.ProductId).HasColumnName("product_id").HasColumnType("varchar(36)").HasMaxLength(36).IsUnicode(false).IsRequired().ValueGeneratedNever();
        builder.Property(e => e.ManufacturerId).HasColumnName("manuf_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.LineItemNumber).HasColumnName("line_item_num").HasColumnType("smallint").ValueGeneratedNever();
        builder.Property(e => e.FromClientId).HasColumnName("from_client_id").HasColumnType("int");
        builder.Property(e => e.FromContractCode).HasColumnName("from_contract_cd").HasColumnType("varchar(18)").HasMaxLength(18).IsUnicode(false);
        builder.Property(e => e.ToClientId).HasColumnName("to_client_id").HasColumnType("int");
        builder.Property(e => e.ToContractCode).HasColumnName("to_contract_cd").HasColumnType("varchar(18)").HasMaxLength(18).IsUnicode(false);
        builder.Property(e => e.QuantityTransferFromGn).HasColumnName("qty_xfer_from_gn").HasColumnType("int").HasDefaultValueSql("((0))").HasSentinel(0);
        builder.Property(e => e.QuantityTransferFromBn).HasColumnName("qty_xfer_from_bn").HasColumnType("int").HasDefaultValueSql("((0))").HasSentinel(0);
        builder.Property(e => e.QuantityTransferFromGs).HasColumnName("qty_xfer_from_gs").HasColumnType("int").HasDefaultValueSql("((0))").HasSentinel(0);
        builder.Property(e => e.QuantityTransferFromBs).HasColumnName("qty_xfer_from_bs").HasColumnType("int").HasDefaultValueSql("((0))").HasSentinel(0);
        builder.Property(e => e.QuantityTransferFromGr).HasColumnName("qty_xfer_from_gr").HasColumnType("int").HasDefaultValueSql("((0))").HasSentinel(0);
        builder.Property(e => e.QuantityTransferToGn).HasColumnName("qty_xfer_to_gn").HasColumnType("int").HasDefaultValueSql("((0))").HasSentinel(0);
        builder.Property(e => e.QuantityTransferToBn).HasColumnName("qty_xfer_to_bn").HasColumnType("int").HasDefaultValueSql("((0))").HasSentinel(0);
        builder.Property(e => e.QuantityTransferToGs).HasColumnName("qty_xfer_to_gs").HasColumnType("int").HasDefaultValueSql("((0))").HasSentinel(0);
        builder.Property(e => e.QuantityTransferToBs).HasColumnName("qty_xfer_to_bs").HasColumnType("int").HasDefaultValueSql("((0))").HasSentinel(0);
        builder.Property(e => e.QuantityTransferToGr).HasColumnName("qty_xfer_to_gr").HasColumnType("int").HasDefaultValueSql("((0))").HasSentinel(0);
        builder.Property(e => e.Comments).HasColumnName("comments").HasColumnType("varchar(255)").HasMaxLength(255).IsUnicode(false);
        builder.Property(e => e.UnitCost).HasColumnName("unit_cost").HasColumnType("decimal(9,2)").HasPrecision(9, 2);
        builder.Property(e => e.GlAccountNumberExpense).HasColumnName("gl_account_num_exp").HasColumnType("char(10)").HasMaxLength(10).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.GlExportToAccountingDate).HasColumnName("gl_export_to_acctng_dt").HasColumnType("smalldatetime");
        builder.Property(e => e.ReasonCode).HasColumnName("reason_cd").HasColumnType("char(8)").HasMaxLength(8).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ReasonCodeType).HasColumnName("reason_cd_type").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.UnitCostAdjustmentCode).HasColumnName("unit_cost_adj_cd").HasColumnType("tinyint");
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
