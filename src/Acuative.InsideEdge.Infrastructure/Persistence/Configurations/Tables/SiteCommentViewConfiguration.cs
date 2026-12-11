using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Configurations.Tables;

internal sealed class SiteCommentViewConfiguration : IEntityTypeConfiguration<SiteCommentView>
{
    public void Configure(EntityTypeBuilder<SiteCommentView> builder)
    {
        builder.ToView("v_site_comments", AppDbContext.LegacySchema);
        builder.HasNoKey();

        builder.Property(e => e.SiteId).HasColumnName("site_id").HasColumnType("int");
        builder.Property(e => e.CommentTypeCode).HasColumnName("comment_type_cd").HasColumnType("char(16)").HasMaxLength(16).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(e => e.Comments).HasColumnName("comments").HasColumnType("varchar(3000)").HasMaxLength(3000).IsUnicode(false).IsRequired();
        builder.Property(e => e.LastUpdateUserId).HasColumnName("last_update_userid").HasColumnType("int");
        builder.Property(e => e.LastUpdateDateTime).HasColumnName("last_update_dt").HasColumnType("datetime");
        builder.Property(e => e.RowVersion).HasColumnName("curr_timestamp").IsRowVersion();
    }
}
