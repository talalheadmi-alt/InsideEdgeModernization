using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class OrderLaborCommentConfiguration : IEntityTypeConfiguration<OrderLaborComment>
{
    public void Configure(EntityTypeBuilder<OrderLaborComment> builder)
    {
        builder.ToTable("order_labor_comments", AppDbContext.LegacySchema, table => table.ExcludeFromMigrations());
        builder.HasKey(e => new { e.OlsTicketNumber, e.CommentTypeCode, e.CommentDate });

        builder.Property(e => e.OlsTicketNumber).HasColumnName("ols_tkt_num").HasColumnType("int").ValueGeneratedNever();
        builder.Property(e => e.CommentTypeCode).HasColumnName("comment_type_cd").HasColumnType("char(16)").HasMaxLength(16).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.CommentDate).HasColumnName("comment_dt").HasColumnType("datetime");
        builder.Property(e => e.Comments).HasColumnName("comments").HasColumnType("varchar(3000)").HasMaxLength(3000).IsUnicode(false).IsRequired();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
        builder.Property(e => e.WorkHours).HasColumnName("work_hrs").HasColumnType("decimal(5,2)").HasPrecision(5, 2);
        builder.Property(e => e.WorkDate).HasColumnName("work_dt").HasColumnType("smalldatetime");
        builder.Property(e => e.LaborCode).HasColumnName("labor_cd").HasColumnType("varchar(24)").HasMaxLength(24).IsUnicode(false);
        builder.Property(e => e.CompletedBy).HasColumnName("completed_by").HasColumnType("int");
        builder.Property(e => e.CompletedDate).HasColumnName("completed_dt").HasColumnType("datetime");
        builder.Property(e => e.OrderLaborTypeCode).HasColumnName("order_labor_type_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.WorkflowStatusCode).HasColumnName("workflow_status_cd").HasColumnType("char(3)").HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(e => e.EnteredDate).HasColumnName("entered_dt").HasColumnType("datetime2");
    }
}
