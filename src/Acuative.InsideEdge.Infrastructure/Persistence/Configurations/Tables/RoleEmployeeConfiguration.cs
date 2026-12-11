using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class RoleEmployeeConfiguration : IEntityTypeConfiguration<RoleEmployee>
{
    public void Configure(EntityTypeBuilder<RoleEmployee> builder)
    {
        builder.ToTable("role_emp", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => new { e.RoleId, e.EmployeeId });

        builder.Property(e => e.RoleId).HasColumnName("role_id").HasColumnType("smallint").ValueGeneratedNever();
        builder.Property(e => e.EmployeeId).HasColumnName("emp_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
    }
}
