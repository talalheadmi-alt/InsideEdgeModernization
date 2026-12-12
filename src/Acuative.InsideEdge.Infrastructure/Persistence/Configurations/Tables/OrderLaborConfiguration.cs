using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class OrderLaborConfiguration : IEntityTypeConfiguration<OrderLabor>
{
    public void Configure(EntityTypeBuilder<OrderLabor> builder)
    {
        builder.ToTable("order_labor", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => e.OlsTicketNumber);

        builder.Property(e => e.OlsTicketNumber).HasColumnName("ols_tkt_num").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.OrderNumber).HasColumnName("order_num").HasColumnType("int");
        builder.Property(e => e.ClientId).HasColumnName("client_id").HasColumnType("int");
        builder.Property(e => e.ContractCode).HasColumnName("contract_cd").HasColumnType("varchar(18)").HasMaxLength(18).IsUnicode(false);
        builder.Property(e => e.ServiceTypeCode).HasColumnName("service_type_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.OrderLaborTypeCode).HasColumnName("order_labor_type_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.StatusCode).HasColumnName("status_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.EnteredDate).HasColumnName("entered_dt").HasColumnType("datetime");
        builder.Property(e => e.PreviousOlsTicketNumber).HasColumnName("prev_ols_tkt_num").HasColumnType("int");
        builder.Property(e => e.MobileStatusIndicator).HasColumnName("mobile_status_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
