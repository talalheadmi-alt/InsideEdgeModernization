using Acuative.InsideEdge.Infrastructure.Persistence.Legacy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Legacy;

internal sealed class LegacyOperationConfiguration : IEntityTypeConfiguration<LegacyOperation>
{
    public void Configure(EntityTypeBuilder<LegacyOperation> builder)
    {
        builder.ToTable("operation", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => e.OperationId);

        builder.Property(e => e.OperationId).HasColumnName("oper_id").HasColumnType("int").ValueGeneratedOnAdd();
        builder.Property(e => e.MenuId).HasColumnName("menu_id").HasColumnType("smallint");
        builder.Property(e => e.OperationName).HasColumnName("oper_name").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
    }
}
