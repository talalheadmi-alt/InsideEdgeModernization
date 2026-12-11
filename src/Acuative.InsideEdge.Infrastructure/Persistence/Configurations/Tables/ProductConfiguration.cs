using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("product", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => new { e.ProductId, e.ManufacturerId });

        builder.Property(e => e.ProductId).HasColumnName("product_id").HasColumnType("varchar(36)").HasMaxLength(36).IsUnicode(false).IsRequired().ValueGeneratedNever();
        builder.Property(e => e.ManufacturerId).HasColumnName("manuf_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.ProductDescription).HasColumnName("product_desc").HasColumnType("varchar(80)").HasMaxLength(80).IsUnicode(false).IsRequired();
        builder.Property(e => e.ProductInventoryTypeCode).HasColumnName("prod_inv_type_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.StockingCode).HasColumnName("stocking_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ProductClassCode).HasColumnName("prod_class_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.SerialIndicator).HasColumnName("serial_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.ManufacturerListPrice).HasColumnName("mfg_list_price").HasColumnType("decimal(9,2)").HasPrecision(9, 2).HasDefaultValueSql("((0))").HasSentinel(0m);
        builder.Property(e => e.LastCost).HasColumnName("last_cost").HasColumnType("decimal(9,2)").HasPrecision(9, 2).HasDefaultValueSql("((0))").HasSentinel(0m);
        builder.Property(e => e.CommissionBaseAmount).HasColumnName("commission_base_amt").HasColumnType("decimal(9,2)").HasPrecision(9, 2).HasDefaultValueSql("((0))").HasSentinel(0m);
        builder.Property(e => e.CountableIndicator).HasColumnName("countable_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ActiveIndicator).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('Y')");
        builder.Property(e => e.Comments).HasColumnName("comments").HasColumnType("varchar(255)").HasMaxLength(255).IsUnicode(false);
        builder.Property(e => e.WebTechOrderIndicator).HasColumnName("web_tech_order_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('N')");
        builder.Property(e => e.TechOrderQuantity).HasColumnName("tech_order_qty").HasColumnType("int").HasDefaultValueSql("((0))").HasSentinel(0);
        builder.Property(e => e.BundledProductIndicator).HasColumnName("bundled_prod_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('N')");
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.IdentityProductId).HasColumnName("idty_product_id").HasColumnType("int").UseIdentityColumn();
        builder.Property(e => e.EnteredBy).HasColumnName("entered_by").HasColumnType("int");
        builder.Property(e => e.EnteredDate).HasColumnName("entered_dt").HasColumnType("smalldatetime");
        builder.Property(e => e.TaxCodeType).HasColumnName("tax_cd_type").HasColumnType("varchar(20)").HasMaxLength(20).IsUnicode(false);
        builder.Property(e => e.MaintenanceTaxCodeType).HasColumnName("maint_tax_cd_type").HasColumnType("varchar(20)").HasMaxLength(20).IsUnicode(false);
        builder.Property(e => e.Product360ConsumableIndicator).HasColumnName("prod_360_consumable_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().HasDefaultValueSql("('Y')");
        builder.Property(e => e.ProductName).HasColumnName("product_name").HasColumnType("varchar(80)").HasMaxLength(80).IsUnicode(false);
    }
}
