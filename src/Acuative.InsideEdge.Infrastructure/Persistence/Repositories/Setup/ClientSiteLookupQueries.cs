using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Dapper;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;

/// <summary>Parameterized read-only SQL of the Client Site Lookups screen (legacy ClientSiteInfo and its procedures).</summary>
public sealed class ClientSiteLookupQueries(IDapperContext dapper) : IClientSiteLookupQueries
{
    private const string ClientSelect =
        "SELECT [client_id] AS ClientId, RTRIM([client_uid]) AS ClientUid, RTRIM([client_name]) AS ClientName, RTRIM([location_prefix]) AS LocationPrefix " +
        "FROM [dbo].[chw_approved_clients] WHERE [active_ind] = 'Y'";

    public Task<IReadOnlyList<CherwellClientOption>> GetCherwellClientsAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<CherwellClientOption>($"{ClientSelect} ORDER BY [client_name], [client_uid];", ct: ct);

    public async Task<CherwellClientOption?> FindCherwellClientAsync(int clientId, string clientUid, CancellationToken ct = default) =>
        (await dapper.QueryAsync<CherwellClientOption>(
            $"{ClientSelect} AND [client_id] = @clientId AND [client_uid] = @clientUid;",
            new { clientId, clientUid = Uid(clientUid) },
            ct: ct)).FirstOrDefault();

    public Task<IReadOnlyList<SiteLookupCodeDto>> GetSiteStatusesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<SiteLookupCodeDto>(
            "SELECT RTRIM([status_cd]) AS Code, RTRIM(ISNULL([status_desc], '')) AS Description, 'N' AS DefaultInd " +
            "FROM [dbo].[status] WHERE [status_type_ind] = 'SITE' AND [active_ind] = 'Y' ORDER BY [status_cd];",
            ct: ct);

    public Task<IReadOnlyList<SiteLookupCodeDto>> GetSiteTypesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<SiteLookupCodeDto>(
            "SELECT RTRIM([site_type_cd]) AS Code, RTRIM(ISNULL([site_type_desc], '')) AS Description, 'N' AS DefaultInd " +
            "FROM [dbo].[site_type] WHERE [active_ind] = 'Y' ORDER BY [site_type_desc];",
            ct: ct);

    public Task<IReadOnlyList<SiteLookupCodeDto>> GetClientStatusesAsync(int clientId, string clientUid, CancellationToken ct = default) =>
        dapper.QueryAsync<SiteLookupCodeDto>(
            "SELECT RTRIM(s.[status_cd]) AS Code, RTRIM(ISNULL(s.[status_desc], '')) AS Description, ISNULL(RTRIM(css.[default_ind]), 'N') AS DefaultInd " +
            "FROM [dbo].[status] s INNER JOIN [dbo].[client_site_status] css " +
            "ON s.[status_cd] = css.[status_cd] AND s.[status_type_ind] = css.[status_type_ind] " +
            "WHERE css.[client_id] = @clientId AND css.[client_uid] = @clientUid AND s.[status_type_ind] = 'SITE' " +
            "AND s.[active_ind] = 'Y' AND css.[active_ind] = 'Y' ORDER BY s.[status_cd];",
            new { clientId, clientUid = Uid(clientUid) },
            ct: ct);

    public Task<IReadOnlyList<SiteLookupCodeDto>> GetClientTypesAsync(int clientId, string clientUid, CancellationToken ct = default) =>
        dapper.QueryAsync<SiteLookupCodeDto>(
            "SELECT RTRIM(st.[site_type_cd]) AS Code, RTRIM(ISNULL(st.[site_type_desc], '')) AS Description, ISNULL(RTRIM(cst.[default_ind]), 'N') AS DefaultInd " +
            "FROM [dbo].[site_type] st INNER JOIN [dbo].[client_site_type] cst ON st.[site_type_cd] = cst.[site_type_cd] " +
            "WHERE cst.[client_id] = @clientId AND cst.[client_uid] = @clientUid AND st.[active_ind] = 'Y' AND cst.[active_ind] = 'Y' " +
            "ORDER BY st.[site_type_desc];",
            new { clientId, clientUid = Uid(clientUid) },
            ct: ct);

    private static DbString Uid(string value) => new() { Value = value, IsAnsi = true, Length = 28 };
}
