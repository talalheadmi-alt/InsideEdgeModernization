using Acuative.InsideEdge.Domain.Setup.Geography;
using Acuative.InsideEdge.Domain.Setup.Shipping;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Shipping.Configurations;

internal sealed class CountryShippingReqConfiguration : IEntityTypeConfiguration<CountryShippingReq>
{
    public void Configure(EntityTypeBuilder<CountryShippingReq> builder)
    {
        builder.ToTable("country_shipping_req", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.ShippingReqId);

        builder.Property(e => e.ShippingReqId).HasColumnName("shipping_req_id").HasColumnType("int").ValueGeneratedOnAdd();
        builder.Property(e => e.Country).HasColumnName("country").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ReqInd).HasColumnName("req_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.Comments).HasColumnName("comments").HasColumnType("varchar(8000)").HasMaxLength(8000).IsUnicode(false);
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.LineItemNum).HasColumnName("line_item_num").HasColumnType("smallint");
    }
}
