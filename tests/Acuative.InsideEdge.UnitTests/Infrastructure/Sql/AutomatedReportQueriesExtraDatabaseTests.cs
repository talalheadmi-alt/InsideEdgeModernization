using Acuative.InsideEdge.Infrastructure.Persistence.Setup.AutomatedReports.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// Extra reads of the Client Inventory / Client Receiving report screens against a local copy of the legacy database
/// (see <see cref="ResultSnapshot"/>): every subclient client, contract clients away from the "ends after now" edge,
/// every app_lookup group and group-name spelling variants, and unusual client ids.
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class AutomatedReportQueriesExtraDatabaseTests
{
    /// <summary>Clients none of whose contracts end close to today, so the "end_dt > now" filter gives the same rows for a year.</summary>
    private const string StableContractClients =
        "FROM [dbo].[client_contract] c WHERE NOT EXISTS (SELECT 1 FROM [dbo].[client_contract] x WHERE x.[client_id] = c.[client_id] " +
        "AND x.[end_dt] BETWEEN DATEADD(day, -30, GETDATE()) AND DATEADD(day, 400, GETDATE()))";

    [LocalDatabaseFact]
    public async Task Automated_report_extra_reads_return_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new AutomatedReportQueries(db.Context);
        var snapshot = new ResultSnapshot("AutomatedReportQueriesExtra");

        // Contract clients: the most contracts with some still active, the most contracts all ended, and single-contract clients.
        var contractClients = await db.QueryAsync<int>(
            "SELECT [client_id] FROM (SELECT TOP (10) c.[client_id] " + StableContractClients +
            " GROUP BY c.[client_id] HAVING MAX(c.[end_dt]) > GETDATE() ORDER BY COUNT(*) DESC, c.[client_id]) a " +
            "UNION SELECT [client_id] FROM (SELECT TOP (6) c.[client_id] " + StableContractClients +
            " GROUP BY c.[client_id] HAVING MAX(c.[end_dt]) <= GETDATE() ORDER BY COUNT(*) DESC, c.[client_id]) e " +
            "UNION SELECT [client_id] FROM (SELECT TOP (4) c.[client_id] " + StableContractClients +
            " GROUP BY c.[client_id] HAVING COUNT(*) = 1 ORDER BY c.[client_id] DESC) o ORDER BY [client_id];");
        var subclientClients = await db.QueryAsync<int>("SELECT DISTINCT [client_id] FROM [dbo].[subclient] ORDER BY [client_id];");
        var clientWithoutContracts = await db.QueryAsync<int>(
            "SELECT TOP (3) [client_id] FROM [dbo].[client] c WHERE NOT EXISTS (SELECT 1 FROM [dbo].[client_contract] x WHERE x.[client_id] = c.[client_id]) " +
            "AND NOT EXISTS (SELECT 1 FROM [dbo].[subclient] s WHERE s.[client_id] = c.[client_id]) ORDER BY [client_id];");
        var inactiveSubclientClients = await db.QueryAsync<int>(
            "SELECT DISTINCT [client_id] FROM [dbo].[subclient] WHERE ISNULL([active_ind], '') <> 'Y' ORDER BY [client_id];");
        var groups = await db.QueryAsync<string>("SELECT DISTINCT [group_name] FROM [dbo].[app_lookup] ORDER BY 1;");
        var absentClientIds = await db.QueryAsync<int>(
            "SELECT v.[id] FROM (VALUES (0), (-2147483648), (2147483647)) v([id]) WHERE NOT EXISTS (SELECT 1 FROM [dbo].[client] c WHERE c.[client_id] = v.[id]) ORDER BY v.[id];");
        Assert.True(contractClients.Count >= 10);
        Assert.NotEmpty(subclientClients);
        Assert.NotEmpty(inactiveSubclientClients);
        Assert.NotEmpty(groups);
        Assert.Equal(3, absentClientIds.Count);

        snapshot.Add("contract clients", contractClients);
        foreach (var clientId in contractClients.Concat(clientWithoutContracts).Concat(absentClientIds))
        {
            snapshot.Add($"client {clientId} exists", await queries.ClientExistsAsync(clientId));
            snapshot.Add($"active contracts {clientId}", await queries.GetActiveContractsAsync(clientId));
            snapshot.Add($"contract codes {clientId}", await queries.GetContractCodesAsync(clientId));
        }

        snapshot.Add("subclient clients", subclientClients);
        snapshot.Add("inactive subclient clients", inactiveSubclientClients);
        foreach (var clientId in subclientClients.Concat(clientWithoutContracts).Concat(absentClientIds))
        {
            snapshot.Add($"active subclients {clientId}", await queries.GetActiveSubclientsAsync(clientId));
            snapshot.Add($"subclient ids {clientId}", await queries.GetSubclientIdsAsync(clientId));
        }

        // Every group, then spelling variants of a numeric group: case, trailing and leading spaces, wildcards, empty, too long.
        foreach (var group in groups)
        {
            snapshot.Add($"app lookup [{group}]", await queries.GetAppLookupAsync(group));
        }

        string[] variants =
        [
            "rptclinv_rpttype", "RPTCLINV_RPTTYPE", "RptClInv_RptType  ", " RptClInv_RptType", "RptClInv%", "RptClInv_RptTyp_",
            "", " ", "PortBandwidth", "portbandwidth ", new string('x', 40), "Coverage Days", "Coverage  Days",
        ];
        foreach (var group in variants)
        {
            snapshot.Add($"app lookup variant [{group}]", await queries.GetAppLookupAsync(group));
        }

        snapshot.Verify();
    }
}
