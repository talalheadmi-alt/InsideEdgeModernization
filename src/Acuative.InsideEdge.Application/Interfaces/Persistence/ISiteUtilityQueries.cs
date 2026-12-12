using Acuative.InsideEdge.Application.Utilities.Contracts;

namespace Acuative.InsideEdge.Application.Interfaces.Persistence;

/// <summary>Read-only queries of the Site Utility screen (legacy SiteComponent).</summary>
public interface ISiteUtilityQueries
{
    /// <summary>The active sites of the Cherwell client by site name and site code.</summary>
    Task<IReadOnlyList<SiteUtilityRowDto>> GetSitesAsync(string clientUid, CancellationToken ct = default);

    /// <summary>The active site, or null (legacy SQL_GET_SITE_TO_ADD).</summary>
    Task<SiteUtilityRowDto?> GetSiteToAddAsync(int siteId, CancellationToken ct = default);

    /// <summary>The site is active and in no site_client row (legacy CanAddSiteToSiteClient).</summary>
    Task<bool> CanAddAsync(int siteId, CancellationToken ct = default);

    /// <summary>The ids of the client's site_client rows.</summary>
    Task<IReadOnlyList<int>> GetClientSiteIdsAsync(string clientUid, CancellationToken ct = default);

    /// <summary>Of the given sites, those that are locked in the database.</summary>
    Task<IReadOnlyList<int>> GetLockedSiteIdsAsync(IReadOnlyCollection<int> siteIds, CancellationToken ct = default);

    Task<IReadOnlyList<UtilityCodeOption>> GetZonesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<UtilityCodeOption>> GetCountriesAsync(CancellationToken ct = default);
}

/// <summary>Writes of the Site Utility screen: usp_i_u_site_siteclient.</summary>
public interface ISiteUtilityStore
{
    /// <summary>Saves the rows serialised the way the legacy XmlSerializer did (ArrayOfSite/Site).</summary>
    Task SaveAsync(IReadOnlyList<SiteUtilityRowDto> rows, int userId, CancellationToken ct = default);
}
