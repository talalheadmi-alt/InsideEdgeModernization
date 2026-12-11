namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.v_site_comments (legacy view, all columns).</summary>
internal sealed class SiteCommentView
{
    public int SiteId { get; set; }
    public string CommentTypeCode { get; set; } = null!;
    public string Comments { get; set; } = null!;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
}
