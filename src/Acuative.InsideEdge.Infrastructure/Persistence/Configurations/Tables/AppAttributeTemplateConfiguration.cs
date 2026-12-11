using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class AppAttributeTemplateConfiguration : IEntityTypeConfiguration<AppAttributeTemplate>
{
    public void Configure(EntityTypeBuilder<AppAttributeTemplate> builder)
    {
        builder.ToTable("app_attribute_template", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => e.TemplateId);

        builder.Property(e => e.TemplateId).HasColumnName("template_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.TemplateName).HasColumnName("template_name").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false).IsRequired();
        builder.Property(e => e.ActiveIndicator).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired().HasDefaultValueSql("('Y')");
        builder.Property(e => e.SequenceNumber).HasColumnName("seq_num").HasColumnType("int");
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.TableName).HasColumnName("table_name").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
    }
}
