namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.site (legacy table, all columns).</summary>
internal sealed class Site
{
    public int SiteId { get; set; }
    public string SiteName { get; set; } = null!;
    public string? SiteAddress1 { get; set; }
    public string? SiteAddress2 { get; set; }
    public string? SiteCity { get; set; }
    public string? SiteState { get; set; }
    public string? SiteZip { get; set; }
    public string? SitePhoneNumber { get; set; }
    public string? SitePhoneExtension { get; set; }
    public string SiteCountry { get; set; } = null!;
    public string? StoreNumber { get; set; }
    public short? Zone { get; set; }
    public int EnteredBy { get; set; }
    public string StatusCode { get; set; } = null!;
    public string StatusTypeIndicator { get; set; } = null!;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
    public string ActiveIndicator { get; set; } = null!;
    public short? DispatchZone { get; set; }
    public string SiteTypeCode { get; set; } = null!;
    public int? SiteBusinessId { get; set; }
    public string SiteLockedIndicator { get; set; } = null!;
    public string? Nickname { get; set; }
    public string? CustomerSiteCode { get; set; }
    public string? Notes { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public string? GeocodeSource { get; set; }
    public string? GeocodeComments { get; set; }
    public string CaCondition { get; set; } = null!;
    public DateTime CreatedDateTime { get; set; }
    public DateTime? ConditionUpdateDateTime { get; set; }
    public bool HealthMap { get; set; } = true;
    public string? FilterGroup { get; set; }
    public string? ClientUserId { get; set; }
    public int? ClientId { get; set; }
    public string? ContractCode { get; set; }
    public string? LocationCode { get; set; }
    public string? IncidentEmails { get; set; }
    public bool UseIncidentEmailsForNoi { get; set; }
    public bool NoiEnabled { get; set; } = true;
    public bool ChwSync { get; set; }
    public string? FullAddress { get; set; }
    public DateTime StatusDateTime { get; set; }
}
