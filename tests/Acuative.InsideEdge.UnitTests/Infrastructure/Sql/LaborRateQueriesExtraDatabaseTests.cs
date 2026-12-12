using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Labor.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// The reads of the labor rates for inputs <see cref="LaborRateQueriesDatabaseTests"/> does not use: contract codes with
/// trailing spaces, another case or longer than the column, clients with many contracts or none with rates, and client
/// searches with LIKE special characters, empty and long names, and take edges (see <see cref="ResultSnapshot"/>).
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class LaborRateQueriesExtraDatabaseTests
{
    [LocalDatabaseFact]
    public async Task Labor_rate_reads_with_edge_inputs_return_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new LaborRateQueries(db.Dapper, db.Context);
        var snapshot = new ResultSnapshot("LaborRateQueriesExtra");

        var withRates = await db.QueryAsync<(int ClientId, string ContractCode)>(
            "SELECT TOP (3) [client_id], RTRIM([contract_cd]) FROM [dbo].[cc_labor_rates] GROUP BY [client_id], [contract_cd] " +
            "HAVING COUNT(*) < 168 ORDER BY [client_id], [contract_cd];");
        var withoutRates = await db.QueryAsync<(int ClientId, string ContractCode)>(
            "SELECT TOP (2) cc.[client_id], RTRIM(cc.[contract_cd]) FROM [dbo].[client_contract] cc " +
            "WHERE NOT EXISTS (SELECT 1 FROM [dbo].[cc_labor_rates] r WHERE r.[client_id] = cc.[client_id] AND r.[contract_cd] = cc.[contract_cd]) " +
            "ORDER BY cc.[client_id], cc.[contract_cd];");
        var busiestClients = await db.QueryAsync<int>(
            "SELECT TOP (3) [client_id] FROM [dbo].[client_contract] GROUP BY [client_id] ORDER BY COUNT(*) DESC, [client_id];");
        Assert.NotEmpty(withRates);

        foreach (var (clientId, contractCode) in withRates.Concat(withoutRates))
        {
            foreach (var (label, code) in new[]
            {
                ("exact", contractCode),
                ("trailing spaces", contractCode + "   "),
                ("lower case", contractCode.ToLowerInvariant()),
                ("leading space", " " + contractCode),
                ("longer than the column", contractCode.PadRight(18) + "ZZ"),
                ("empty", string.Empty),
            })
            {
                await snapshot.AddAsync($"contract {clientId} {label}", () => queries.FindContractAsync(clientId, code));
                await snapshot.AddAsync($"rates {clientId} {label}", () => queries.GetRatesAsync(clientId, code));
            }

            await snapshot.AddAsync($"contract of client 0 {contractCode}", () => queries.FindContractAsync(0, contractCode));
        }

        foreach (var clientId in busiestClients.Concat(withoutRates.Select(c => c.ClientId)).Append(0).Distinct())
        {
            await snapshot.AddAsync($"contracts of {clientId}", () => queries.GetContractsAsync(clientId));
        }

        var clientNames = await db.QueryAsync<string>(
            "SELECT TOP (3) RTRIM([client_name]) FROM [dbo].[client] c WHERE EXISTS (SELECT 1 FROM [dbo].[client_contract] cc WHERE cc.[client_id] = c.[client_id]) " +
            "AND LEN([client_name]) > 3 ORDER BY [client_id];");
        var names = new List<string?> { string.Empty, " ", "[", "[A", "\\", "a%", "a_", "%%", "'", "at&t", "AT&T S", new string('A', 120), "\t" };
        foreach (var name in clientNames)
        {
            names.Add(name);
            names.Add(name.ToLowerInvariant());
            names.Add(name[..3]);
            names.Add(name + " ");
        }

        foreach (var name in names)
        {
            await snapshot.AddAsync($"clients '{name}'", () => queries.SearchClientsAsync(null, name, 25));
        }

        foreach (var take in new[] { -1, 0, 1, 2, 1000 })
        {
            await snapshot.AddAsync($"clients 'B' take {take}", () => queries.SearchClientsAsync(null, "B", take));
            await snapshot.AddAsync($"client {busiestClients[0]} or 'A' take {take}", () => queries.SearchClientsAsync(busiestClients[0], "A", take));
        }

        await snapshot.AddAsync("unknown client or 'A'", () => queries.SearchClientsAsync(-999, "A", 10));
        await snapshot.AddAsync("unknown client, no name", () => queries.SearchClientsAsync(-999, null, 10));
        await snapshot.AddAsync("client without a match of the name", () => queries.SearchClientsAsync(busiestClients[0], "ZZZZ", 10));
        await snapshot.AddAsync("client without contract", async () => await queries.SearchClientsAsync(
            (await db.QueryAsync<int>("SELECT TOP (1) c.[client_id] FROM [dbo].[client] c WHERE NOT EXISTS (SELECT 1 FROM [dbo].[client_contract] cc WHERE cc.[client_id] = c.[client_id]) ORDER BY c.[client_id];"))[0],
            null,
            10));
        await snapshot.AddAsync("no client, no name", () => queries.SearchClientsAsync(null, null, 10));

        snapshot.Verify();
    }
}
