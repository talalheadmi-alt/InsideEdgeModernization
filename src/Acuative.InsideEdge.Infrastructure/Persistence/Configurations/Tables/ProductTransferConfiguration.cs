using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class ProductTransferConfiguration : IEntityTypeConfiguration<ProductTransfer>
{
    public void Configure(EntityTypeBuilder<ProductTransfer> builder)
    {
        builder.ToTable("prod_xfer", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => e.ProductTransferNumber);

        builder.Property(e => e.ProductTransferNumber).HasColumnName("prod_xfer_num").HasColumnType("int").ValueGeneratedOnAdd();
        builder.Property(e => e.OlsTicketNumber).HasColumnName("ols_tkt_num").HasColumnType("int");
        builder.Property(e => e.ToWarehouseId).HasColumnName("to_whse_id").HasColumnType("int");
        builder.Property(e => e.FromWarehouseId).HasColumnName("from_whse_id").HasColumnType("int");
        builder.Property(e => e.ProductTransferDate).HasColumnName("prod_xfer_dt").HasColumnType("smalldatetime");
        builder.Property(e => e.Comments).HasColumnName("comments").HasColumnType("varchar(255)").HasMaxLength(255).IsUnicode(false);
        builder.Property(e => e.TransactionCode).HasColumnName("trans_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.SiteId).HasColumnName("site_id").HasColumnType("int");
        builder.Property(e => e.VendorId).HasColumnName("vndr_id").HasColumnType("int");
    }
}
