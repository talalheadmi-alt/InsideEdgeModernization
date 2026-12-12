using Acuative.InsideEdge.Application.Setup.Sites.Contracts;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Sites.Services;

/// <summary>Client Site Lookups (legacy menu "ClientSiteInfo"): the site statuses and site types of a Cherwell client.</summary>
public interface IClientSiteLookupService
{
    Task<IReadOnlyList<CherwellClientOption>> GetClientsAsync(CancellationToken ct = default);

    /// <summary>Not found when the client is not an active Cherwell client.</summary>
    Task<Result<ClientSiteLookupsDto>> GetAsync(int clientId, string clientUid, CancellationToken ct = default);

    Task<Result<ClientSiteLookupsDto>> SaveAsync(int clientId, string clientUid, SaveClientSiteLookupsRequest request, CancellationToken ct = default);
}
