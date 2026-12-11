using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class ProductChangeConfiguration : IEntityTypeConfiguration<ProductChange>
{
    public void Configure(EntityTypeBuilder<ProductChange> builder)
    {
        builder.ToTable("prod_chg", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => new { e.ProductId, e.ManufacturerId, e.LastChangedDateTime });

        builder.Property(e => e.ProductId).HasColumnName("product_id").HasColumnType("varchar(36)").HasMaxLength(36).IsUnicode(false).IsRequired().ValueGeneratedNever();
        builder.Property(e => e.ManufacturerId).HasColumnName("manuf_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.LastChangedDateTime).HasColumnName("last_changed_dt").HasColumnType("datetime").ValueGeneratedNever();
        builder.Property(e => e.OldBundledProductIndicator).HasColumnName("old_bundled_prod_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.NewBundledProductIndicator).HasColumnName("new_bundled_prod_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.OldProductInventoryTypeCode).HasColumnName("old_prod_inv_type_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.NewProductInventoryTypeCode).HasColumnName("new_prod_inv_type_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.OldCountableIndicator).HasColumnName("old_countable_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.NewCountableIndicator).HasColumnName("new_countable_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.OldActiveIndicator).HasColumnName("old_active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.NewActiveIndicator).HasColumnName("new_active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.OldManufacturerListPrice).HasColumnName("old_mfg_list_price").HasColumnType("decimal(9,2)").HasPrecision(9, 2).HasDefaultValueSql("((0))").HasSentinel(0m);
        builder.Property(e => e.NewManufacturerListPrice).HasColumnName("new_mfg_list_price").HasColumnType("decimal(9,2)").HasPrecision(9, 2).HasDefaultValueSql("((0))").HasSentinel(0m);
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.MergedToProductId).HasColumnName("merged_to_product_id").HasColumnType("varchar(36)").HasMaxLength(36).IsUnicode(false);
        builder.Property(e => e.MergedToManufacturerId).HasColumnName("merged_to_manuf_id").HasColumnType("int");
        builder.Property(e => e.OldSerialIndicator).HasColumnName("old_serial_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.NewSerialIndicator).HasColumnName("new_serial_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.OldTaxCodeType).HasColumnName("old_tax_cd_type").HasColumnType("varchar(20)").HasMaxLength(20).IsUnicode(false);
        builder.Property(e => e.NewTaxCodeType).HasColumnName("new_tax_cd_type").HasColumnType("varchar(20)").HasMaxLength(20).IsUnicode(false);
        builder.Property(e => e.OldMaintenanceTaxCodeType).HasColumnName("old_maint_tax_cd_type").HasColumnType("varchar(20)").HasMaxLength(20).IsUnicode(false);
        builder.Property(e => e.NewMaintenanceTaxCodeType).HasColumnName("new_maint_tax_cd_type").HasColumnType("varchar(20)").HasMaxLength(20).IsUnicode(false);
        builder.Property(e => e.OldProduct360ConsumableIndicator).HasColumnName("old_prod_360_consumable_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.NewProduct360ConsumableIndicator).HasColumnName("new_prod_360_consumable_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
    }
}
