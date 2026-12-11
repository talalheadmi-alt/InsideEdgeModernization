using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.ToTable("employee", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
            table.HasTrigger("trc_employee");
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
        builder.Property(e => e.Comments).HasColumnName("comments").HasColumnType("varchar(255)").HasMaxLength(255).IsUnicode(false);
        builder.Property(e => e.HireDate).HasColumnName("hire_dt").HasColumnType("smalldatetime");
        builder.Property(e => e.TerminationDate).HasColumnName("term_dt").HasColumnType("smalldatetime");
        builder.Property(e => e.OfficeCode).HasColumnName("office_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.TruckId).HasColumnName("truck_id").HasColumnType("int");
        builder.Property(e => e.Company).HasColumnName("company").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.Zone).HasColumnName("zone").HasColumnType("smallint");
        builder.Property(e => e.PayrollIdNumber).HasColumnName("payroll_id_num").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.ReportsTo).HasColumnName("reports_to").HasColumnType("int");
        builder.Property(e => e.ConsultantIndicator).HasColumnName("consultant_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.CommissionPayableIndicator).HasColumnName("comm_payable_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('N')");
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.ShipToHoldLocationIndicator).HasColumnName("ship_to_hold_loc_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.Employee360ValidIndicator).HasColumnName("emp_360_valid_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('N')");
        builder.Property(e => e.GpsSourceCode).HasColumnName("gps_source_cd").HasColumnType("char(2)").HasMaxLength(2).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('N')");
        builder.Property(e => e.EmployeeEmploymentTypeCode).HasColumnName("emp_employment_type_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.DispatchZone).HasColumnName("dispatch_zone").HasColumnType("smallint");
        builder.Property(e => e.CreatedDateTime).HasColumnName("created_dt").HasColumnType("datetime2(0)").HasDefaultValueSql("(getdate())");
        builder.Property(e => e.PayrollEmailAddress).HasColumnName("payroll_email_addr").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
    }
}
