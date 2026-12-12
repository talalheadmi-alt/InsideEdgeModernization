using Acuative.InsideEdge.Domain.Setup.Employees;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Configurations;

internal sealed class EmpTitleConfiguration : IEntityTypeConfiguration<EmpTitle>
{
    public void Configure(EntityTypeBuilder<EmpTitle> builder)
    {
        builder.ToTable("emp_title", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.EmpTitleCd);

        builder.Property(e => e.EmpTitleCd).HasColumnName("emp_title_cd").HasColumnType("char(5)").HasMaxLength(5).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.EmpTitleDesc).HasColumnName("emp_title_desc").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
    }
}
