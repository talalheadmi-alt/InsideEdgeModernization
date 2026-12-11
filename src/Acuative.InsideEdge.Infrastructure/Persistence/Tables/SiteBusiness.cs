namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.site_business (legacy table, all columns).</summary>
internal sealed class SiteBusiness
{
    public int SiteBusinessId { get; set; }
    public string SiteBusinessDescription { get; set; } = null!;
    public string ActiveIndicator { get; set; } = null!;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
}
