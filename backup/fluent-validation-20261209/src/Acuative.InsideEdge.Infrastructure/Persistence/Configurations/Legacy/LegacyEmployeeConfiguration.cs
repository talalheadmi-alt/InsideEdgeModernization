using Acuative.InsideEdge.Infrastructure.Persistence.Legacy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Legacy;

internal sealed class LegacyEmployeeConfiguration : IEntityTypeConfiguration<LegacyEmployee>
{
    public void Configure(EntityTypeBuilder<LegacyEmployee> builder)
    {
        builder.ToTable("employee", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
            table.HasTrigger("trc_employee_v2");
        });
        builder.HasKey(e => e.EmployeeId);

        builder.Property(e => e.EmployeeId).HasColumnName("emp_id").HasColumnType("int").ValueGeneratedOnAdd();
        builder.Property(e => e.LanId).HasColumnName("emp_lan_id").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.FirstName).HasColumnName("emp_first_name").HasColumnType("varchar(30)").HasMaxLength(30).IsUnicode(false);
        builder.Property(e => e.LastName).HasColumnName("emp_last_name").HasColumnType("varchar(30)").HasMaxLength(30).IsUnicode(false);
        builder.Property(e => e.DepartmentId).HasColumnName("dept_id").HasColumnType("char(6)").HasMaxLength(6).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.TitleCode).HasColumnName("emp_title_cd").HasColumnType("char(5)").HasMaxLength(5).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.Email).HasColumnName("emp_email_addr").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.Address1).HasColumnName("emp_addr_1").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.Address2).HasColumnName("emp_addr_2").HasColumnType("varchar(100)").HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.City).HasColumnName("emp_city").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.State).HasColumnName("emp_state").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.Zip).HasColumnName("emp_zip").HasColumnType("char(9)").HasMaxLength(9).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.Country).HasColumnName("emp_country").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
    }
}
