using Acuative.InsideEdge.Domain.Setup.Administration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Administration.Configurations;

internal sealed class AppResourceConfiguration : IEntityTypeConfiguration<AppResource>
{
    public void Configure(EntityTypeBuilder<AppResource> builder)
    {
        builder.ToTable("app_resource", AppDbContext.LegacySchema, table =>
        {
            table.ExcludeFromMigrations();
        });

        builder.HasKey(e => e.ResourceId);

        builder.Property(e => e.ResourceId).HasColumnName("resource_id").HasColumnType("int").ValueGeneratedOnAdd();
        builder.Property(e => e.AppId).HasColumnName("app_id").HasColumnType("smallint");
        builder.Property(e => e.GroupId).HasColumnName("group_id").HasColumnType("smallint");
        builder.Property(e => e.ResourceName).HasColumnName("resource_name").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.VarcharValue).HasColumnName("varchar_value").HasColumnType("varchar(255)").HasMaxLength(255).IsUnicode(false);
        builder.Property(e => e.TextValue).HasColumnName("text_value").HasColumnType("text").IsUnicode(false);
        builder.Property(e => e.DevComments).HasColumnName("dev_comments").HasColumnType("text").IsUnicode(false);
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDt).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
