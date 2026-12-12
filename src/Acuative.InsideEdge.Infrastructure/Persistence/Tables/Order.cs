namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.orders: the order site, client, date and status columns the portal reads (read-only).</summary>
internal sealed class Order
{
    public int OrderNumber { get; set; }
    public string SiteName { get; set; } = null!;
    public string SiteAddress1 { get; set; } = null!;
    public string SiteCity { get; set; } = null!;
    public string? SiteState { get; set; }
    public string SiteZip { get; set; } = null!;
    public string SiteCountry { get; set; } = null!;
    public int? ClientId { get; set; }
    public string? ContractCode { get; set; }
    public DateTime EnteredDate { get; set; }
    public DateTime? CompletedDate { get; set; }
    public string StatusCode { get; set; } = null!;
    public string StatusTypeIndicator { get; set; } = null!;
    public byte[] RowVersion { get; set; } = null!;
}
