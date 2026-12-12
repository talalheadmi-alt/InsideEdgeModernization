using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class ClientBillingServiceConfiguration : IEntityTypeConfiguration<ClientBillingService>
{
    public void Configure(EntityTypeBuilder<ClientBillingService> builder)
    {
        builder.ToTable("cc_billing_service", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => new { e.ClientId, e.ContractCode, e.InvoiceOption, e.ServiceTypeCode });

        builder.Property(e => e.ClientId).HasColumnName("client_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.ContractCode).HasColumnName("contract_cd").HasColumnType("varchar(18)").HasMaxLength(18).IsUnicode(false).IsRequired();
        builder.Property(e => e.InvoiceOption).HasColumnName("invoice_option").HasColumnType("smallint").ValueGeneratedNever();
        builder.Property(e => e.ServiceTypeCode).HasColumnName("service_type_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.ReportableIndicator).HasColumnName("reportable_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
