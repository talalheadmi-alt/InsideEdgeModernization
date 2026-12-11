using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class WfmGroupDepartmentConfiguration : IEntityTypeConfiguration<WfmGroupDepartment>
{
    public void Configure(EntityTypeBuilder<WfmGroupDepartment> builder)
    {
        builder.ToTable("wfm_group_departments", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => new { e.WfmGroupCode, e.DepartmentId });

        builder.Property(e => e.WfmGroupCode).HasColumnName("wfm_group_cd").HasColumnType("char(4)").HasMaxLength(4).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.DepartmentId).HasColumnName("dept_id").HasColumnType("char(6)").HasMaxLength(6).IsUnicode(false).IsFixedLength();
    }
}
