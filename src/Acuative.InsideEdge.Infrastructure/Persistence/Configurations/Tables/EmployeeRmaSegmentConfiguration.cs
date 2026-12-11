using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class EmployeeRmaSegmentConfiguration : IEntityTypeConfiguration<EmployeeRmaSegment>
{
    public void Configure(EntityTypeBuilder<EmployeeRmaSegment> builder)
    {
        builder.ToTable("emp_rma_seg", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => new { e.EmployeeRmaNumber, e.ProductId, e.ManufacturerId, e.ClientId, e.ContractCode });

        builder.Property(e => e.EmployeeRmaNumber).HasColumnName("emp_rma_num").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.ProductId).HasColumnName("product_id").HasColumnType("varchar(36)").HasMaxLength(36).IsUnicode(false).IsRequired().ValueGeneratedNever();
        builder.Property(e => e.ManufacturerId).HasColumnName("manuf_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.ClientId).HasColumnName("client_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.ContractCode).HasColumnName("contract_cd").HasColumnType("varchar(18)").HasMaxLength(18).IsUnicode(false).IsRequired().ValueGeneratedNever();
        builder.Property(e => e.OpsTicketNumber).HasColumnName("ops_tkt_num").HasColumnType("int");
        builder.Property(e => e.ReconciledDate).HasColumnName("reconciled_dt").HasColumnType("smalldatetime");
        builder.Property(e => e.ClientOwnedIndicator).HasColumnName("client_owned_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.StatusCode).HasColumnName("status_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.StatusTypeIndicator).HasColumnName("status_type_ind").HasColumnType("char(5)").HasMaxLength(5).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.QuantityToReturnGn).HasColumnName("qty_to_rtn_gn").HasColumnType("int");
        builder.Property(e => e.QuantityToReturnBn).HasColumnName("qty_to_rtn_bn").HasColumnType("int");
        builder.Property(e => e.QuantityToReturnGs).HasColumnName("qty_to_rtn_gs").HasColumnType("int");
        builder.Property(e => e.QuantityToReturnBs).HasColumnName("qty_to_rtn_bs").HasColumnType("int");
        builder.Property(e => e.QuantityToReturnGr).HasColumnName("qty_to_rtn_gr").HasColumnType("int");
        builder.Property(e => e.QuantityReturnedGn).HasColumnName("qty_rtnd_gn").HasColumnType("int");
        builder.Property(e => e.QuantityReturnedBn).HasColumnName("qty_rtnd_bn").HasColumnType("int");
        builder.Property(e => e.QuantityReturnedGs).HasColumnName("qty_rtnd_gs").HasColumnType("int");
        builder.Property(e => e.QuantityReturnedBs).HasColumnName("qty_rtnd_bs").HasColumnType("int");
        builder.Property(e => e.QuantityReturnedGr).HasColumnName("qty_rtnd_gr").HasColumnType("int");
        builder.Property(e => e.Comments).HasColumnName("comments").HasColumnType("varchar(255)").HasMaxLength(255).IsUnicode(false);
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
