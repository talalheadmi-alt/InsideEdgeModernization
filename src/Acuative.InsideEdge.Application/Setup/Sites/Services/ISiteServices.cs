using Acuative.InsideEdge.Application.Setup.Sites.Contracts;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Sites.Services;

/// <summary>The Sites screen (legacy menu "Sites", SitesMaint.cs): search, the site form and its dropdowns.</summary>
public interface ISiteService
{
    /// <summary>Legacy Search Site bar: one of the nine Search By options and its value, paged on the server.</summary>
    Task<Result<PagedResult<SiteSummaryDto>>> SearchAsync(SiteSearchRequest request, CancellationToken ct = default);

    Task<Result<SiteDto>> GetAsync(int siteId, CancellationToken ct = default);

    Task<Result<SiteDto>> CreateAsync(CreateSiteRequest request, CancellationToken ct = default);

    Task<Result<SiteDto>> UpdateAsync(int siteId, UpdateSiteRequest request, CancellationToken ct = default);

    /// <summary>The signed-in user's sub-form permission "Edit Locked Sites".</summary>
    Task<SiteOptions> GetOptionsAsync(CancellationToken ct = default);

    Task<IReadOnlyList<SiteCountryOption>> GetCountriesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<SiteCodeOption>> GetSearchCountriesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<SiteClientOption>> GetClientsAsync(CancellationToken ct = default);

    /// <summary>The statuses, types and client banners of a client (no client: every active status and type, no banner).</summary>
    Task<SiteClientCodes> GetClientCodesAsync(string? clientUid, CancellationToken ct = default);

    /// <summary>Legacy address control: the cities of a zip and the Region and Zone it gives.</summary>
    Task<Result<SiteZipLookup>> LookupZipAsync(string? zip, string? country, CancellationToken ct = default);

    /// <summary>The Site History popup (legacy SiteHistory.cs): the site_chg rows of the site.</summary>
    Task<Result<IReadOnlyList<SiteHistoryEntry>>> GetHistoryAsync(int siteId, CancellationToken ct = default);
}

/// <summary>The Site Comments popup (legacy Site_Comments.cs and usp_site_comments): one comment per site.</summary>
public interface ISiteCommentService
{
    /// <summary>The comment of the site; a site without one returns no text and no rowVersion.</summary>
    Task<Result<SiteCommentDto>> GetAsync(int siteId, CancellationToken ct = default);

    /// <summary>Adds the comment when the site has none, otherwise changes it (the rowVersion must match).</summary>
    Task<Result<SiteCommentDto>> SaveAsync(int siteId, SaveSiteCommentRequest request, CancellationToken ct = default);

    Task<Result> DeleteAsync(int siteId, CancellationToken ct = default);
}

/// <summary>The Site Contacts popup (legacy ContactScreen in SiteContact mode): contact, site_contact and contact_phone_num.</summary>
public interface ISiteContactService
{
    Task<Result<IReadOnlyList<SiteContactSummary>>> GetAllAsync(int siteId, CancellationToken ct = default);

    Task<Result<SiteContactDto>> GetAsync(int siteId, int contactId, CancellationToken ct = default);

    Task<IReadOnlyList<SiteCodeOption>> GetContactTypesAsync(CancellationToken ct = default);

    Task<Result<SiteContactDto>> CreateAsync(int siteId, SaveSiteContactRequest request, CancellationToken ct = default);

    Task<Result<SiteContactDto>> UpdateAsync(int siteId, int contactId, SaveSiteContactRequest request, CancellationToken ct = default);

    Task<Result> DeleteAsync(int siteId, int contactId, CancellationToken ct = default);
}
