using Acuative.InsideEdge.Domain.Setup.Employees;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Configurations;

internal sealed class EmpPhoneTypeConfiguration : IEntityTypeConfiguration<EmpPhoneType>
{
    public void Configure(EntityTypeBuilder<EmpPhoneType> builder)
    {
        builder.ToTable("emp_phone_type", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.EmpPhoneTypeCd);

        builder.Property(e => e.EmpPhoneTypeCd).HasColumnName("emp_phone_type_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.EmpPhoneTypeDesc).HasColumnName("emp_phone_type_desc").HasColumnType("varchar(20)").HasMaxLength(20).IsUnicode(false);
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
