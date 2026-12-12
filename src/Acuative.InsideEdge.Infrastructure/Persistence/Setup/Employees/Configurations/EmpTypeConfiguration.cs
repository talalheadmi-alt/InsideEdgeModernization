using Acuative.InsideEdge.Domain.Setup.Employees;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Configurations;

internal sealed class EmpTypeConfiguration : IEntityTypeConfiguration<EmpType>
{
    public void Configure(EntityTypeBuilder<EmpType> builder)
    {
        builder.ToTable("emp_type", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.EmpTypeCd);

        builder.Property(e => e.EmpTypeCd).HasColumnName("emp_type_cd").HasColumnType("char(4)").HasMaxLength(4).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.EmpTypeDesc).HasColumnName("emp_type_desc").HasColumnType("varchar(35)").HasMaxLength(35).IsUnicode(false);
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.ZoneReqInd).HasColumnName("zone_req_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.DispatchZoneReqInd).HasColumnName("dispatch_zone_req_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
    }
}
