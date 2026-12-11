using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class RoleOperationPermissionConfiguration : IEntityTypeConfiguration<RoleOperationPermission>
{
    public void Configure(EntityTypeBuilder<RoleOperationPermission> builder)
    {
        builder.ToTable("role_oper_perm", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => new { e.RoleId, e.OperationId });

        builder.Property(e => e.RoleId).HasColumnName("role_id").HasColumnType("smallint").ValueGeneratedNever();
        builder.Property(e => e.OperationId).HasColumnName("oper_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.PermissionInd).HasColumnName("permission_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
