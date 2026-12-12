using Acuative.InsideEdge.Application.Setup.Sites.Contracts;
using Acuative.InsideEdge.Application.Setup.Sites.Persistence;
using Acuative.InsideEdge.Domain.Setup.ReferenceCodes;
using Acuative.InsideEdge.Domain.Setup.Sites;
using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Sites.Queries;

/// <summary>
/// The reads of the Client Site Lookups screen (legacy ClientSiteInfo and its procedures), as LINQ queries on the legacy
/// chw_approved_clients, site_type, client_site_type, status and client_site_status tables.
/// </summary>
public sealed class ClientSiteLookupQueries(AppDbContext context) : IClientSiteLookupQueries
{
    /// <summary>The size of client_uid; the legacy varchar(28) parameter cut a longer value to it before comparing.</summary>
    private const int ClientUserIdLength = 28;

    public async Task<IReadOnlyList<CherwellClientOption>> GetCherwellClientsAsync(CancellationToken ct = default) =>
        await ActiveCherwellClients()
            .OrderBy(c => c.ClientName)
            .ThenBy(c => c.ClientUserId)
            .Select(c => new CherwellClientOption(c.ClientId, c.ClientUserId.TrimEnd(), c.ClientName!.TrimEnd(), c.LocationPrefix.TrimEnd()))
            .ToListAsync(ct);

    public async Task<CherwellClientOption?> FindCherwellClientAsync(int clientId, string clientUid, CancellationToken ct = default)
    {
        var clientUserId = TruncateClientUserId(clientUid);
        return (await ActiveCherwellClients()
                .Where(c => c.ClientId == clientId && c.ClientUserId == clientUserId)
                .Select(c => new CherwellClientOption(c.ClientId, c.ClientUserId.TrimEnd(), c.ClientName!.TrimEnd(), c.LocationPrefix.TrimEnd()))
                .ToListAsync(ct))
            .FirstOrDefault();
    }

    public async Task<IReadOnlyList<SiteLookupCodeDto>> GetSiteStatusesAsync(CancellationToken ct = default) =>
        await context.Set<Status>()
            .Where(s => s.StatusTypeInd == "SITE" && s.ActiveInd == "Y")
            .OrderBy(s => s.StatusCd)
            .Select(s => new SiteLookupCodeDto(s.StatusCd.TrimEnd(), s.StatusDesc.TrimEnd(), "N"))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<SiteLookupCodeDto>> GetSiteTypesAsync(CancellationToken ct = default) =>
        await context.Set<SiteType>()
            .Where(t => t.ActiveIndicator == "Y")
            .OrderBy(t => t.SiteTypeDescription)
            .Select(t => new SiteLookupCodeDto(t.SiteTypeCode.TrimEnd(), t.SiteTypeDescription.TrimEnd(), "N"))
            .ToListAsync(ct);

    /// <summary>The active site statuses that are active for the client, with the client's default flag.</summary>
    public async Task<IReadOnlyList<SiteLookupCodeDto>> GetClientStatusesAsync(int clientId, string clientUid, CancellationToken ct = default) =>
        await (
                from status in context.Set<Status>()
                join clientStatus in context.Set<ClientSiteStatus>()
                    on new { status.StatusCd, status.StatusTypeInd } equals new { clientStatus.StatusCd, clientStatus.StatusTypeInd }
                where clientStatus.ClientId == clientId
                      && clientStatus.ClientUid == clientUid
                      && status.StatusTypeInd == "SITE"
                      && status.ActiveInd == "Y"
                      && clientStatus.ActiveInd == "Y"
                orderby status.StatusCd
                select new SiteLookupCodeDto(status.StatusCd.TrimEnd(), status.StatusDesc.TrimEnd(), clientStatus.DefaultInd.TrimEnd()))
            .ToListAsync(ct);

    /// <summary>The active site types that are active for the client, with the client's default flag.</summary>
    public async Task<IReadOnlyList<SiteLookupCodeDto>> GetClientTypesAsync(int clientId, string clientUid, CancellationToken ct = default)
    {
        var clientUserId = TruncateClientUserId(clientUid);
        return await (
                from siteType in context.Set<SiteType>()
                join clientType in context.Set<ClientSiteType>() on siteType.SiteTypeCode equals clientType.SiteTypeCd
                where clientType.ClientId == clientId
                      && clientType.ClientUid == clientUserId
                      && siteType.ActiveIndicator == "Y"
                      && clientType.ActiveInd == "Y"
                orderby siteType.SiteTypeDescription
                select new SiteLookupCodeDto(siteType.SiteTypeCode.TrimEnd(), siteType.SiteTypeDescription.TrimEnd(), clientType.DefaultInd.TrimEnd()))
            .ToListAsync(ct);
    }

    private IQueryable<CherwellApprovedClient> ActiveCherwellClients() =>
        context.Set<CherwellApprovedClient>().Where(c => c.ActiveIndicator == "Y");

    private static string TruncateClientUserId(string value) => value is { Length: > ClientUserIdLength } ? value[..ClientUserIdLength] : value;
}
