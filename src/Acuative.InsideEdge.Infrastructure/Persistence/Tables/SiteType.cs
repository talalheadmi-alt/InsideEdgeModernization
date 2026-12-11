namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.site_type (legacy table, all columns).</summary>
internal sealed class SiteType
{
    public string SiteTypeCode { get; set; } = null!;
    public string SiteTypeDescription { get; set; } = null!;
    public string ActiveIndicator { get; set; } = null!;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
}
