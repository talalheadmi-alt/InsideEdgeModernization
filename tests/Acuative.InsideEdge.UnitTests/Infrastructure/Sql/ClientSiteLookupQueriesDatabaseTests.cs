using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Sites.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>Every read of the Client Site Lookups screen against a local copy of the legacy database (see <see cref="ResultSnapshot"/>).</summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class ClientSiteLookupQueriesDatabaseTests
{
    [LocalDatabaseFact]
    public async Task Client_site_lookup_reads_return_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new ClientSiteLookupQueries(db.Context);
        var snapshot = new ResultSnapshot("ClientSiteLookupQueries");

        var clients = await db.QueryAsync<(int Id, string Uid)>(
            "SELECT [client_id], RTRIM([client_uid]) FROM [dbo].[client_site_status] " +
            "UNION SELECT [client_id], RTRIM([client_uid]) FROM [dbo].[client_site_type] " +
            "UNION SELECT [client_id], RTRIM([client_uid]) FROM (SELECT TOP (10) [client_id], [client_uid] FROM [dbo].[chw_approved_clients] ORDER BY [client_id], [client_uid]) f " +
            "ORDER BY 1, 2;");
        Assert.NotEmpty(clients);

        snapshot.Add("cherwell clients", await queries.GetCherwellClientsAsync());
        snapshot.Add("site statuses", await queries.GetSiteStatusesAsync());
        snapshot.Add("site types", await queries.GetSiteTypesAsync());
        foreach (var (id, uid) in clients.Append((clients[0].Id, clients[0].Uid.ToLowerInvariant())).Append((-1, "NONE")))
        {
            snapshot.Add($"cherwell client {id} {uid}", await queries.FindCherwellClientAsync(id, uid));
            snapshot.Add($"client statuses {id} {uid}", await queries.GetClientStatusesAsync(id, uid));
            snapshot.Add($"client types {id} {uid}", await queries.GetClientTypesAsync(id, uid));
        }

        snapshot.Verify();
    }
}
