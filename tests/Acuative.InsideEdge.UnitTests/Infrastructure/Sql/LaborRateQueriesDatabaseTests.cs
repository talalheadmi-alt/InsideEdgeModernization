using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Labor.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>Every read of the labor rates against a local copy of the legacy database (see <see cref="ResultSnapshot"/>).</summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class LaborRateQueriesDatabaseTests
{
    [LocalDatabaseFact]
    public async Task Labor_rate_reads_return_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new LaborRateQueries(db.Dapper, db.Context);
        var snapshot = new ResultSnapshot("LaborRateQueries");

        var contracts = await db.QueryAsync<(int ClientId, string ContractCd)>(
            "SELECT [client_id], [contract_cd] FROM (SELECT TOP (6) [client_id], RTRIM([contract_cd]) AS [contract_cd] FROM [dbo].[client_contract] ORDER BY [client_id] DESC, [contract_cd]) l " +
            "UNION SELECT [client_id], [contract_cd] FROM (SELECT TOP (6) cc.[client_id], RTRIM(cc.[contract_cd]) AS [contract_cd] FROM [dbo].[client_contract] cc " +
            "WHERE EXISTS (SELECT 1 FROM [dbo].[cc_labor_rates] r WHERE r.[client_id] = cc.[client_id] AND r.[contract_cd] = cc.[contract_cd]) ORDER BY cc.[client_id], cc.[contract_cd]) r " +
            "ORDER BY 1, 2;");
        Assert.NotEmpty(contracts);

        foreach (var (clientId, contractCd) in contracts.Append((-1, "NONE")))
        {
            snapshot.Add($"contract {clientId} {contractCd}", await queries.FindContractAsync(clientId, contractCd));
            snapshot.Add($"rates {clientId} {contractCd}", await queries.GetRatesAsync(clientId, contractCd));
        }

        foreach (var clientId in contracts.Select(c => c.ClientId).Distinct().Append(-1))
        {
            snapshot.Add($"contracts of {clientId}", await queries.GetContractsAsync(clientId));
            snapshot.Add($"client {clientId}", await queries.SearchClientsAsync(clientId, null, 20));
        }

        foreach (var (name, take) in new (string?, int)[] { ("A", 20), ("AC", 50), ("S", 5), ("%", 20), ("_", 20), ("ZZZZ", 20), (null, 20) })
        {
            snapshot.Add($"clients '{name}' take {take}", await queries.SearchClientsAsync(null, name, take));
        }

        snapshot.Add("client or name", await queries.SearchClientsAsync(contracts[0].ClientId, "B", 30));

        snapshot.Verify();
    }
}
