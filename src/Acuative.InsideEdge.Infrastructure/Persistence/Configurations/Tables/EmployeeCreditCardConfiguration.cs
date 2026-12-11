using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class EmployeeCreditCardConfiguration : IEntityTypeConfiguration<EmployeeCreditCard>
{
    public void Configure(EntityTypeBuilder<EmployeeCreditCard> builder)
    {
        builder.ToTable("emp_credit", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => new { e.CreditCardTypeCode, e.CreditCardNumber, e.EmployeeId });

        builder.Property(e => e.CreditCardTypeCode).HasColumnName("credit_card_type_cd").HasColumnType("char(10)").HasMaxLength(10).IsUnicode(false).IsFixedLength().IsRequired().ValueGeneratedNever();
        builder.Property(e => e.CreditCardNumber).HasColumnName("credit_card_num").HasColumnType("char(15)").HasMaxLength(15).IsUnicode(false).IsFixedLength().IsRequired().ValueGeneratedNever();
        builder.Property(e => e.EmployeeId).HasColumnName("emp_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.ExpireDate).HasColumnName("expire_dt").HasColumnType("smalldatetime");
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
