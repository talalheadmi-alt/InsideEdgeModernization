using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class OrderProductSegmentSerialConfiguration : IEntityTypeConfiguration<OrderProductSegmentSerial>
{
    public void Configure(EntityTypeBuilder<OrderProductSegmentSerial> builder)
    {
        builder.ToTable("order_prod_seg_ser", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => new { e.OpsTicketNumber, e.ProductTypeCode, e.ProductId, e.ManufacturerId, e.ClientOwnedIndicator, e.RentalYears, e.SerialNumber });

        builder.Property(e => e.OpsTicketNumber).HasColumnName("ops_tkt_num").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.ProductTypeCode).HasColumnName("prod_type_cd").HasColumnType("char(2)").HasMaxLength(2).IsUnicode(false).IsFixedLength().IsRequired().ValueGeneratedNever();
        builder.Property(e => e.ProductId).HasColumnName("product_id").HasColumnType("varchar(36)").HasMaxLength(36).IsUnicode(false).IsRequired().ValueGeneratedNever();
        builder.Property(e => e.ManufacturerId).HasColumnName("manuf_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.ClientOwnedIndicator).HasColumnName("client_owned_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().ValueGeneratedNever();
        builder.Property(e => e.RentalYears).HasColumnName("rental_years").HasColumnType("smallint").ValueGeneratedNever();
        builder.Property(e => e.SerialNumber).HasColumnName("serial_num").HasColumnType("char(50)").HasMaxLength(50).IsUnicode(false).IsFixedLength().IsRequired().ValueGeneratedNever();
        builder.Property(e => e.LeftOnSiteIndicator).HasColumnName("left_on_site_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().HasDefaultValueSql("('N')");
        builder.Property(e => e.StatusCode).HasColumnName("status_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.StatusTypeIndicator).HasColumnName("status_type_ind").HasColumnType("char(5)").HasMaxLength(5).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.UnitCost).HasColumnName("unit_cost").HasColumnType("decimal(9,2)").HasPrecision(9, 2).HasDefaultValueSql("((0))").HasSentinel(0m);
        builder.Property(e => e.PurchaseDate).HasColumnName("purchase_dt").HasColumnType("smalldatetime");
        builder.Property(e => e.CreatedDateTime).HasColumnName("created_dt").HasColumnType("datetime2").HasDefaultValueSql("(getdate())");
    }
}
