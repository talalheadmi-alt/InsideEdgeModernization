namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.site_client (legacy table, all columns).</summary>
internal sealed class SiteClient
{
    public int SiteId { get; set; }
    public string ClientUserId { get; set; } = null!;
    public string? StoreNumber { get; set; }
    public string? CustomerSiteCode { get; set; }
    public string? CaLocationCode { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
    public string ActiveIndicator { get; set; } = null!;
    public string? IncidentEmails { get; set; }
    public bool ChwSync { get; set; }
    public DateTime? SiteLocalDateTime { get; set; }
    public bool UseIncidentEmailsForNoi { get; set; }
    public bool NoiEnabled { get; set; } = true;
}
