using Acuative.InsideEdge.Domain.Setup.Employees;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Configurations;

internal sealed class CorpCreditCardsConfiguration : IEntityTypeConfiguration<CorpCreditCards>
{
    public void Configure(EntityTypeBuilder<CorpCreditCards> builder)
    {
        builder.ToTable("corp_credit_cards", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.CreditCardTypeCd);

        builder.Property(e => e.CreditCardTypeCd).HasColumnName("credit_card_type_cd").HasColumnType("char(10)").HasMaxLength(10).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.CreditCardDesc).HasColumnName("credit_card_desc").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
