using Acuative.InsideEdge.Domain.Setup.Clients;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Clients.Configurations;

internal sealed class ClientBillingTypeConfiguration : IEntityTypeConfiguration<ClientBillingType>
{
    public void Configure(EntityTypeBuilder<ClientBillingType> builder)
    {
        builder.ToTable("client_billing_type", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.BillingTypeCd);

        builder.Property(e => e.BillingTypeCd).HasColumnName("billing_type_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.BillingDesc).HasColumnName("billing_desc").HasColumnType("varchar(80)").HasMaxLength(80).IsUnicode(false);
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.BillingTypeInd).HasColumnName("billing_type_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
    }
}
