using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class EmployeeEmployeeTypeConfiguration : IEntityTypeConfiguration<EmployeeEmployeeType>
{
    public void Configure(EntityTypeBuilder<EmployeeEmployeeType> builder)
    {
        builder.ToTable("emp_emp_type", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => new { e.EmployeeTypeCode, e.EmployeeId });

        builder.Property(e => e.EmployeeTypeCode).HasColumnName("emp_type_cd").HasColumnType("char(4)").HasMaxLength(4).IsUnicode(false).IsFixedLength().IsRequired().ValueGeneratedNever();
        builder.Property(e => e.EmployeeId).HasColumnName("emp_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
