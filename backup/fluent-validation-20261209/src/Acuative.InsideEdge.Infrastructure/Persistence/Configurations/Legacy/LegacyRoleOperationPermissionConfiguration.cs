using Acuative.InsideEdge.Infrastructure.Persistence.Legacy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Legacy;

internal sealed class LegacyRoleOperationPermissionConfiguration : IEntityTypeConfiguration<LegacyRoleOperationPermission>
{
    public void Configure(EntityTypeBuilder<LegacyRoleOperationPermission> builder)
    {
        builder.ToTable("role_oper_perm", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => new { e.RoleId, e.OperationId });

        builder.Property(e => e.RoleId).HasColumnName("role_id").HasColumnType("smallint").ValueGeneratedNever();
        builder.Property(e => e.OperationId).HasColumnName("oper_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.PermissionInd).HasColumnName("permission_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
    }
}
