using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("orders", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => e.OrderNumber);

        builder.Property(e => e.OrderNumber).HasColumnName("order_num").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.SiteName).HasColumnName("site_name").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false).IsRequired();
        builder.Property(e => e.SiteAddress1).HasColumnName("site_addr_1").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false).IsRequired();
        builder.Property(e => e.SiteCity).HasColumnName("site_city").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false).IsRequired();
        builder.Property(e => e.SiteState).HasColumnName("site_state").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.SiteZip).HasColumnName("site_zip").HasColumnType("char(9)").HasMaxLength(9).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.SiteCountry).HasColumnName("site_country").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.ClientId).HasColumnName("client_id").HasColumnType("int");
        builder.Property(e => e.ContractCode).HasColumnName("contract_cd").HasColumnType("varchar(18)").HasMaxLength(18).IsUnicode(false);
        builder.Property(e => e.EnteredDate).HasColumnName("entered_dt").HasColumnType("datetime");
        builder.Property(e => e.CompletedDate).HasColumnName("completed_dt").HasColumnType("datetime");
        builder.Property(e => e.StatusCode).HasColumnName("status_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.StatusTypeIndicator).HasColumnName("status_type_ind").HasColumnType("char(5)").HasMaxLength(5).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
