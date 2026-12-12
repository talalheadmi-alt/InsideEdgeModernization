using Acuative.InsideEdge.Infrastructure.Persistence.Setup.AutomatedReports.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>Every read of the Client Inventory / Client Receiving report screens against a local copy of the legacy database (see <see cref="ResultSnapshot"/>).</summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class AutomatedReportQueriesDatabaseTests
{
    [LocalDatabaseFact]
    public async Task Automated_report_reads_return_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new AutomatedReportQueries(db.Context);
        var snapshot = new ResultSnapshot("AutomatedReportQueries");

        var clients = await db.QueryAsync<int>(
            "SELECT [client_id] FROM (SELECT TOP (8) [client_id] FROM [dbo].[client_contract] GROUP BY [client_id] ORDER BY COUNT(*) DESC, [client_id]) c " +
            "UNION SELECT [client_id] FROM (SELECT TOP (5) [client_id] FROM [dbo].[subclient] GROUP BY [client_id] ORDER BY COUNT(*) DESC, [client_id]) s " +
            "UNION SELECT [client_id] FROM (SELECT TOP (3) [client_id] FROM [dbo].[client] ORDER BY [client_id]) f ORDER BY [client_id];");
        var groups = await db.QueryAsync<string>("SELECT DISTINCT TOP (12) RTRIM([group_name]) FROM [dbo].[app_lookup] ORDER BY 1;");
        Assert.NotEmpty(clients);
        Assert.NotEmpty(groups);

        snapshot.Add("clients", await queries.GetClientsAsync());
        foreach (var clientId in clients.Append(-1))
        {
            snapshot.Add($"client {clientId} exists", await queries.ClientExistsAsync(clientId));
            snapshot.Add($"active contracts {clientId}", await queries.GetActiveContractsAsync(clientId));
            snapshot.Add($"contract codes {clientId}", await queries.GetContractCodesAsync(clientId));
            snapshot.Add($"active subclients {clientId}", await queries.GetActiveSubclientsAsync(clientId));
            snapshot.Add($"subclient ids {clientId}", await queries.GetSubclientIdsAsync(clientId));
        }

        snapshot.Add("serial attributes", await queries.GetSerialAttributesAsync());
        foreach (var group in groups.Append("NO SUCH GROUP"))
        {
            snapshot.Add($"app lookup {group}", await queries.GetAppLookupAsync(group));
        }

        snapshot.Verify();
    }
}
