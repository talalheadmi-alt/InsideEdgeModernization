using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class AppAttributeConfiguration : IEntityTypeConfiguration<AppAttribute>
{
    public void Configure(EntityTypeBuilder<AppAttribute> builder)
    {
        builder.ToTable("app_attribute", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => new { e.TemplateId, e.AttributeId });

        builder.Property(e => e.TemplateId).HasColumnName("template_id").HasColumnType("int").HasDefaultValueSql("((1))").ValueGeneratedNever();
        builder.Property(e => e.AttributeId).HasColumnName("attribute_id").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.AttributeName).HasColumnName("attribute_name").HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false).IsRequired();
        builder.Property(e => e.AttributeDescription).HasColumnName("attribute_desc").HasColumnType("varchar(80)").HasMaxLength(80).IsUnicode(false);
        builder.Property(e => e.DataTypeId).HasColumnName("data_type_id").HasColumnType("int");
        builder.Property(e => e.DataValidationId).HasColumnName("data_validation_id").HasColumnType("int");
        builder.Property(e => e.ActiveIndicator).HasColumnName("active_ind").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.DefaultValue).HasColumnName("default_value").HasColumnType("sql_variant");
        builder.Property(e => e.SequenceNumber).HasColumnName("seq_num").HasColumnType("int");
        builder.Property(e => e.IsEditable).HasColumnName("is_editable").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().HasDefaultValueSql("('Y')");
        builder.Property(e => e.IsScreenVisible).HasColumnName("is_screen_visible").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().HasDefaultValueSql("('Y')");
        builder.Property(e => e.IsClientVisible).HasColumnName("is_client_visible").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().HasDefaultValueSql("('Y')");
        builder.Property(e => e.IsReportable).HasColumnName("is_reportable").HasColumnType("char(1)").HasMaxLength(1).IsUnicode(false).IsFixedLength().HasDefaultValueSql("('Y')");
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
