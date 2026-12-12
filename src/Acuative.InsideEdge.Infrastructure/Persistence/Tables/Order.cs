namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.orders: the order site columns the portal reads (read-only).</summary>
internal sealed class Order
{
    public int OrderNumber { get; set; }
    public string SiteName { get; set; } = null!;
    public string SiteAddress1 { get; set; } = null!;
    public string SiteCity { get; set; } = null!;
    public string? SiteState { get; set; }
    public string SiteZip { get; set; } = null!;
    public byte[] RowVersion { get; set; } = null!;
}
