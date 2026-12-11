namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.site_chg (legacy table, all columns).</summary>
internal sealed class SiteChange
{
    public int SiteId { get; set; }
    public DateTime LastChangedDateTime { get; set; }
    public string? OldSiteName { get; set; }
    public string? NewSiteName { get; set; }
    public string? OldSiteAddress1 { get; set; }
    public string? NewSiteAddress1 { get; set; }
    public string? OldSiteCity { get; set; }
    public string? NewSiteCity { get; set; }
    public string? OldSiteState { get; set; }
    public string? NewSiteState { get; set; }
    public string? OldSiteZip { get; set; }
    public string? NewSiteZip { get; set; }
    public string? OldStoreNumber { get; set; }
    public string? NewStoreNumber { get; set; }
    public string? OldSitePhoneNumber { get; set; }
    public string? NewSitePhoneNumber { get; set; }
    public string? OldSiteCountry { get; set; }
    public string? NewSiteCountry { get; set; }
    public string? OldStatusCode { get; set; }
    public string? NewStatusCode { get; set; }
    public string? ReasonCode { get; set; }
    public string? ReasonCodeType { get; set; }
    public string? Comments { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
    public int? MergedToSiteId { get; set; }
    public string? OldActiveIndicator { get; set; }
    public string? NewActiveIndicator { get; set; }
}
