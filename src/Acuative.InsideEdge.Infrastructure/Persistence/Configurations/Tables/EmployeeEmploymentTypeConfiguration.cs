using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class EmployeeEmploymentTypeConfiguration : IEntityTypeConfiguration<EmployeeEmploymentType>
{
    public void Configure(EntityTypeBuilder<EmployeeEmploymentType> builder)
    {
        builder.ToTable("emp_employment_type", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => e.EmployeeEmploymentTypeCode);

        builder.Property(e => e.EmployeeEmploymentTypeCode).HasColumnName("emp_employment_type_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired().ValueGeneratedNever();
        builder.Property(e => e.EmployeeEmploymentTypeDescription).HasColumnName("emp_employment_type_desc").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false).IsRequired();
        builder.Property(e => e.ActiveIndicator).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('Y')");
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.ConsultantIndicator).HasColumnName("consultant_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('Y')");
        builder.Property(e => e.EmploymentTypeIndicator).HasColumnName("employment_type_ind").HasColumnType("char(6)").HasMaxLength(6).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.FfaAccountType).HasColumnName("ffa_account_type").HasColumnType("varchar(10)").HasMaxLength(10).IsUnicode(false);
        builder.Property(e => e.EmploymentType360ValidIndicator).HasColumnName("employment_type_360_valid_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('N')");
        builder.Property(e => e.ValidateOverlapIndicator).HasColumnName("validate_overlap_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('Y')");
        builder.Property(e => e.ValidateSkillsIndicator).HasColumnName("validate_skills_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('Y')");
        builder.Property(e => e.ValidatePartsIndicator).HasColumnName("validate_parts_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('Y')");
        builder.Property(e => e.PayrollEmailIndicator).HasColumnName("payroll_email_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('N')");
    }
}
