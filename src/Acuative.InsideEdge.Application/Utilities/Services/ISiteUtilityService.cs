using Acuative.InsideEdge.Application.Utilities.Contracts;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Utilities.Services;

/// <summary>Site Utility (legacy menu "SiteUtility").</summary>
public interface ISiteUtilityService
{
    Task<SiteUtilityLookupsDto> GetLookupsAsync(CancellationToken ct = default);

    Task<Result<SiteUtilityDto>> GetAsync(int clientId, string clientUid, CancellationToken ct = default);

    /// <summary>The site the Add Site dialog adds (legacy CanAddSiteToSiteClient, then GetSiteToAdd).</summary>
    Task<Result<SiteUtilityRowDto>> GetSiteToAddAsync(int siteId, CancellationToken ct = default);

    Task<Result<SiteUtilityDto>> SaveAsync(int clientId, string clientUid, SaveSiteUtilityRequest request, CancellationToken ct = default);
}
