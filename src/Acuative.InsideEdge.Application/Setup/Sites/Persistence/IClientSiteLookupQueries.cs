using Acuative.InsideEdge.Application.Setup.Sites.Contracts;

namespace Acuative.InsideEdge.Application.Setup.Sites.Persistence;

/// <summary>Read-only queries of the Client Site Lookups screen (legacy ClientSiteInfo).</summary>
public interface IClientSiteLookupQueries
{
    /// <summary>Active Cherwell clients (chw_approved_clients.active_ind = 'Y'), ordered by name.</summary>
    Task<IReadOnlyList<CherwellClientOption>> GetCherwellClientsAsync(CancellationToken ct = default);

    /// <summary>The active Cherwell client, or null.</summary>
    Task<CherwellClientOption?> FindCherwellClientAsync(int clientId, string clientUid, CancellationToken ct = default);

    /// <summary>Active SITE statuses (legacy SQL_GET_SITE_STATUS), ordered by code.</summary>
    Task<IReadOnlyList<SiteLookupCodeDto>> GetSiteStatusesAsync(CancellationToken ct = default);

    /// <summary>Active site types (legacy SQL_GET_SITE_TYPE).</summary>
    Task<IReadOnlyList<SiteLookupCodeDto>> GetSiteTypesAsync(CancellationToken ct = default);

    /// <summary>Statuses of the client: active assignment of an active SITE status (usp_get_client_site_status_exclusive).</summary>
    Task<IReadOnlyList<SiteLookupCodeDto>> GetClientStatusesAsync(int clientId, string clientUid, CancellationToken ct = default);

    /// <summary>Types of the client: active assignment of an active site type (usp_get_client_site_type_exclusive).</summary>
    Task<IReadOnlyList<SiteLookupCodeDto>> GetClientTypesAsync(int clientId, string clientUid, CancellationToken ct = default);
}
