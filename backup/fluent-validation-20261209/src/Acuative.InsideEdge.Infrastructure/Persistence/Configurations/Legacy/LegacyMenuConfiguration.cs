using Acuative.InsideEdge.Infrastructure.Persistence.Legacy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Legacy;

internal sealed class LegacyMenuConfiguration : IEntityTypeConfiguration<LegacyMenu>
{
    public void Configure(EntityTypeBuilder<LegacyMenu> builder)
    {
        builder.ToTable("menu", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => e.MenuId);

        builder.Property(e => e.MenuId).HasColumnName("menu_id").HasColumnType("smallint").ValueGeneratedOnAdd();
        builder.Property(e => e.ParentMenuId).HasColumnName("parent_menu_id").HasColumnType("smallint");
        builder.Property(e => e.MenuName).HasColumnName("menu_name").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.DisplayMenuName).HasColumnName("display_menu_name").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.DisplayInd).HasColumnName("display_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
    }
}
