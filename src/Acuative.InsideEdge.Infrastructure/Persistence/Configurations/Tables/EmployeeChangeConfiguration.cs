using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class EmployeeChangeConfiguration : IEntityTypeConfiguration<EmployeeChange>
{
    public void Configure(EntityTypeBuilder<EmployeeChange> builder)
    {
        builder.ToTable("emp_chg", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => new { e.EmployeeId, e.LastChangedDateTime });

        builder.Property(e => e.EmployeeId).HasColumnName("emp_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.LastChangedDateTime).HasColumnName("last_changed_dt").HasColumnType("datetime").ValueGeneratedNever();
        builder.Property(e => e.OldEmployeeTypeCode).HasColumnName("old_emp_type_cd").HasColumnType("char(4)").HasMaxLength(4).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.NewEmployeeTypeCode).HasColumnName("new_emp_type_cd").HasColumnType("char(4)").HasMaxLength(4).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ReasonCode).HasColumnName("reason_cd").HasColumnType("char(8)").HasMaxLength(8).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.ReasonCodeType).HasColumnName("reason_cd_type").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.OldHireDate).HasColumnName("old_hire_dt").HasColumnType("smalldatetime");
        builder.Property(e => e.NewHireDate).HasColumnName("new_hire_dt").HasColumnType("smalldatetime");
        builder.Property(e => e.OldTerminationDate).HasColumnName("old_term_dt").HasColumnType("smalldatetime");
        builder.Property(e => e.NewTerminationDate).HasColumnName("new_term_dt").HasColumnType("smalldatetime");
        builder.Property(e => e.OldConsultantIndicator).HasColumnName("old_consultant_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.NewConsultantIndicator).HasColumnName("new_consultant_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastChangedBy).HasColumnName("last_changed_by").HasColumnType("int");
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.Comments).HasColumnName("comments").HasColumnType("varchar(255)").HasMaxLength(255).IsUnicode(false);
        builder.Property(e => e.OldEmployeeEmploymentTypeCode).HasColumnName("old_emp_employment_type_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.NewEmployeeEmploymentTypeCode).HasColumnName("new_emp_employment_type_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.OldActiveIndicator).HasColumnName("old_active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.NewActiveIndicator).HasColumnName("new_active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
    }
}
