using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class OrderProductSegmentConfiguration : IEntityTypeConfiguration<OrderProductSegment>
{
    public void Configure(EntityTypeBuilder<OrderProductSegment> builder)
    {
        builder.ToTable("order_prod_seg", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => new { e.OpsTicketNumber, e.ProductId, e.ManufacturerId, e.ClientOwnedIndicator, e.ProductTypeCode, e.RentalYears });

        builder.Property(e => e.OpsTicketNumber).HasColumnName("ops_tkt_num").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.ProductId).HasColumnName("product_id").HasColumnType("varchar(36)").HasMaxLength(36).IsUnicode(false).IsRequired().ValueGeneratedNever();
        builder.Property(e => e.ManufacturerId).HasColumnName("manuf_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.ClientOwnedIndicator).HasColumnName("client_owned_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().ValueGeneratedNever();
        builder.Property(e => e.ProductTypeCode).HasColumnName("prod_type_cd").HasColumnType("char(2)").HasMaxLength(2).IsUnicode(false).IsFixedLength().IsRequired().ValueGeneratedNever();
        builder.Property(e => e.RentalYears).HasColumnName("rental_years").HasColumnType("smallint").ValueGeneratedNever();
        builder.Property(e => e.ClientId).HasColumnName("client_id").HasColumnType("int");
        builder.Property(e => e.ContractCode).HasColumnName("contract_cd").HasColumnType("varchar(18)").HasMaxLength(18).IsUnicode(false);
    }
}
