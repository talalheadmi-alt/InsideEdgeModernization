using Acuative.InsideEdge.Domain.Setup.Inventory;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Inventory.Configurations;

internal sealed class WhseBinConfiguration : IEntityTypeConfiguration<WhseBin>
{
    public void Configure(EntityTypeBuilder<WhseBin> builder)
    {
        builder.ToTable("whse_bin", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => new { e.WhseId, e.Rack, e.Upright, e.Shelf });

        builder.Property(e => e.WhseId).HasColumnName("whse_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.Rack).HasColumnName("rack").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.Upright).HasColumnName("upright").HasColumnType("tinyint").ValueGeneratedNever();
        builder.Property(e => e.Shelf).HasColumnName("shelf").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().ValueGeneratedNever();
        builder.Property(e => e.Comments).HasColumnName("comments").HasColumnType("varchar(255)").HasMaxLength(255).IsUnicode(false);
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.ActiveInd).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength();
    }
}
