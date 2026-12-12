using Acuative.InsideEdge.Domain.Setup.Clients;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Clients.Configurations;

internal sealed class ClientBillingFreqConfiguration : IEntityTypeConfiguration<ClientBillingFreq>
{
    public void Configure(EntityTypeBuilder<ClientBillingFreq> builder)
    {
        builder.ToTable("client_billing_freq", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.BillingFreq);

        builder.Property(e => e.BillingFreq).HasColumnName("billing_freq").HasColumnType("char(2)").HasMaxLength(2).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.BillingFreqDesc).HasColumnName("billing_freq_desc").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.BillingTypeInd).HasColumnName("billing_type_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.BillingMo).HasColumnName("billing_mo").HasColumnType("smallint");
    }
}
