namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.client_site_business (legacy table, all columns).</summary>
internal sealed class ClientSiteBusiness
{
    public int ClientId { get; set; }
    public string ClientUserId { get; set; } = null!;
    public string? ContractCode { get; set; }
    public int SiteBusinessId { get; set; }
    public string ActiveIndicator { get; set; } = null!;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
}
