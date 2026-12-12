namespace Acuative.InsideEdge.Application.Setup.Sites.Contracts;

/// <summary>An active Cherwell client (chw_approved_clients, active_ind 'Y'), the legacy "Cherwell Client" picker.</summary>
public sealed record CherwellClientOption(int ClientId, string ClientUid, string? ClientName, string? LocationPrefix);

/// <summary>A site status or site type code with its description; DefaultInd is 'Y' on the client's default.</summary>
public sealed record SiteLookupCodeDto(string Code, string Description, string DefaultInd);

/// <summary>
/// The site lookups of one Cherwell client: the codes assigned to it (active codes of active assignments, like
/// usp_get_client_site_status_exclusive / usp_get_client_site_type_exclusive) and the codes it does not use yet.
/// </summary>
public sealed record ClientSiteLookupsDto(
    int ClientId,
    string ClientUid,
    string? ClientName,
    IReadOnlyList<SiteLookupCodeDto> Statuses,
    IReadOnlyList<SiteLookupCodeDto> AvailableStatuses,
    IReadOnlyList<SiteLookupCodeDto> Types,
    IReadOnlyList<SiteLookupCodeDto> AvailableTypes);

/// <summary>
/// The complete list of codes a client uses and its default (legacy SaveClientSiteStatus / SaveClientSiteType):
/// codes left out are removed, new codes are added, and the default is moved when it changed.
/// </summary>
public sealed class SaveClientSiteCodesRequest
{
    public IReadOnlyList<string>? Codes { get; set; }

    public string? DefaultCode { get; set; }
}

/// <summary>One Save of the legacy screen: the site statuses and/or the site types (null = leave that list unchanged).</summary>
public sealed class SaveClientSiteLookupsRequest
{
    public SaveClientSiteCodesRequest? Statuses { get; set; }

    public SaveClientSiteCodesRequest? Types { get; set; }
}
