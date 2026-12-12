using Acuative.InsideEdge.Domain.Setup.Clients;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Clients.Configurations;

internal sealed class TermsOfBillingConfiguration : IEntityTypeConfiguration<TermsOfBilling>
{
    public void Configure(EntityTypeBuilder<TermsOfBilling> builder)
    {
        builder.ToTable("terms_of_billing", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.TermsCd);

        builder.Property(e => e.TermsCd).HasColumnName("terms_cd").HasColumnType("char(10)").HasMaxLength(10).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.TermsCdDesc).HasColumnName("terms_cd_desc").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
