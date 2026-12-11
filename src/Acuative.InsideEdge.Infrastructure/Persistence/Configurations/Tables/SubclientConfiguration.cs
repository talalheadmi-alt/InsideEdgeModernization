using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class SubclientConfiguration : IEntityTypeConfiguration<Subclient>
{
    public void Configure(EntityTypeBuilder<Subclient> builder)
    {
        builder.ToTable("subclient", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => e.SubclientId);

        builder.Property(e => e.SubclientId).HasColumnName("subclient_id").HasColumnType("int").ValueGeneratedOnAdd();
        builder.Property(e => e.ClientId).HasColumnName("client_id").HasColumnType("int");
        builder.Property(e => e.SubclientName).HasColumnName("subclient_name").HasColumnType("varchar(30)").HasMaxLength(30).IsUnicode(false).IsRequired();
        builder.Property(e => e.ActiveIndicator).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('Y')");
        builder.Property(e => e.GroupInvoiceIndicator).HasColumnName("group_invoice_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.AccountingCustomerCode).HasColumnName("acctng_cust_cd").HasColumnType("int");
    }
}
