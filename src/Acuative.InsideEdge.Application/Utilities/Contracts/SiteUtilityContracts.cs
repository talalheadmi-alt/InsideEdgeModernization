using Acuative.InsideEdge.Application.Setup.Sites.Contracts;

namespace Acuative.InsideEdge.Application.Utilities.Contracts;

/// <summary>A site row of the Site Utility grid (legacy SQL_GET_ACTIVE_SITES_FOR_CLIENT_UID / SQL_GET_SITE_TO_ADD).</summary>
public sealed record SiteUtilityRowDto
{
    public int SiteId { get; init; }
    public string? SiteName { get; init; }
    public string? Address1 { get; init; }
    public string? Address2 { get; init; }
    public string? City { get; init; }
    public string? State { get; init; }
    public string? Zip { get; init; }
    public string? Phone { get; init; }
    public string? PhoneExtension { get; init; }
    public string? Country { get; init; }
    public string? StoreNumber { get; init; }
    public short? Zone { get; init; }
    public string? EnteredByName { get; init; }
    public DateTime? CreatedDate { get; init; }
    public string? LastUpdatedBy { get; init; }
    public DateTime? LastUpdateDate { get; init; }
    public string? StatusCode { get; init; }
    public string? StatusTypeIndicator { get; init; }
    public string? ActiveIndicator { get; init; }
    public short? DispatchZone { get; init; }
    public string? SiteTypeCode { get; init; }
    public int? SiteBusinessId { get; init; }
    public string? SiteLockedIndicator { get; init; }
    public string? Nickname { get; init; }
    public string? CustomerSiteCode { get; init; }
    public string? Notes { get; init; }
    public decimal? Latitude { get; init; }
    public decimal? Longitude { get; init; }
    public string? GeocodeSource { get; init; }
    public string? GeocodeComments { get; init; }
    public string? CaCondition { get; init; }
    public DateTime? ConditionUpdateDate { get; init; }
    public string? ClientUserId { get; init; }
    public string? CaLocationCode { get; init; }
    public string? IncidentEmails { get; init; }
    public bool? ChwSync { get; init; }
    public DateTime? SiteLocalDate { get; init; }
    public bool? UseIncidentEmailsForNoi { get; init; }
    public bool? NoiEnabled { get; init; }

    /// <summary>A site column changed (site row update and a site_chg row).</summary>
    public bool SiteUpdated { get; init; }

    /// <summary>A site_client column changed.</summary>
    public bool SiteClientUpdated { get; init; }

    /// <summary>Added with Add Site: a new site_client row.</summary>
    public bool NewSiteClient { get; init; }
}

public sealed record SiteUtilityDto(
    int ClientId,
    string ClientUid,
    IReadOnlyList<SiteUtilityRowDto> Sites,
    IReadOnlyList<UtilityCodeOption> Statuses,
    IReadOnlyList<UtilityCodeOption> SiteTypes,
    string? DefaultStatusCode,
    string? DefaultSiteTypeCode,
    bool CanEditLockedSites);

/// <summary>The Cherwell clients of the client combo and the lookups of the grid's combo columns (legacy GetAllZones / GetAllCountries).</summary>
public sealed record SiteUtilityLookupsDto(
    IReadOnlyList<CherwellClientOption> Clients,
    IReadOnlyList<UtilityCodeOption> Zones,
    IReadOnlyList<UtilityCodeOption> Countries);

public sealed record SaveSiteUtilityRequest(IReadOnlyList<SiteUtilityRowDto>? Sites);
