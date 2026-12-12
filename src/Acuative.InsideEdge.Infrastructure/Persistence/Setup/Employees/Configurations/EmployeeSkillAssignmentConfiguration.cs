using Acuative.InsideEdge.Domain.Setup.Employees;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Configurations;

/// <summary>Legacy dbo.emp_emp_skill_set (shared with the WinForms application; never migrated).</summary>
internal sealed class EmployeeSkillAssignmentConfiguration : IEntityTypeConfiguration<EmployeeSkillAssignment>
{
    public void Configure(EntityTypeBuilder<EmployeeSkillAssignment> builder)
    {
        builder.ToTable("emp_emp_skill_set", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => new { e.SkillCode, e.EmployeeId });

        builder.Property(e => e.SkillCode).HasColumnName("emp_skill_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.EmployeeId).HasColumnName("emp_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.Proficiency).HasColumnName("emp_skill_proficiency").HasColumnType("decimal(2,1)");
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.StartDate).HasColumnName("start_dt").HasColumnType("smalldatetime");
        builder.Property(e => e.EndDate).HasColumnName("end_dt").HasColumnType("smalldatetime");
    }
}
