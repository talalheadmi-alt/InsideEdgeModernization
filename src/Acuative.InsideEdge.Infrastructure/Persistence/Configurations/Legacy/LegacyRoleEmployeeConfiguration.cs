using Acuative.InsideEdge.Infrastructure.Persistence.Legacy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Legacy;

internal sealed class LegacyRoleEmployeeConfiguration : IEntityTypeConfiguration<LegacyRoleEmployee>
{
    public void Configure(EntityTypeBuilder<LegacyRoleEmployee> builder)
    {
        builder.ToTable("role_emp", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => new { e.RoleId, e.EmployeeId });

        builder.Property(e => e.RoleId).HasColumnName("role_id").HasColumnType("smallint").ValueGeneratedNever();
        builder.Property(e => e.EmployeeId).HasColumnName("emp_id").HasColumnType("int").ValueGeneratedNever();
    }
}
