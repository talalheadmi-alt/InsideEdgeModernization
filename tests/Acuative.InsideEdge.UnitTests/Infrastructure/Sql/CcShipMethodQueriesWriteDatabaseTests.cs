using Acuative.InsideEdge.Application.Setup.Shipping.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Shipping.Queries;
using Inputs = Acuative.InsideEdge.UnitTests.Infrastructure.Sql.CcShipMethodQueriesExtraDatabaseTests.Inputs;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// The writes of the Ship Method Markup screen (insert and markup update) against the local database, each scenario in
/// its own transaction that is always rolled back. The outcome of every call and the rows read back are recorded.
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class CcShipMethodQueriesWriteDatabaseTests
{
    private const string SelectRows =
        "SELECT [client_id], [contract_cd], DATALENGTH([contract_cd]) AS contract_length, [ship_cd], [markup_pct], [last_update_userid], " +
        "[last_update_dt], [curr_timestamp] FROM [dbo].[cc_ship_method] WHERE [client_id] IN (@ClientA, @ClientB) " +
        "ORDER BY [client_id], [contract_cd], [ship_cd];";

    private static readonly DateTime WrittenAt = new(2021, 3, 4, 5, 6, 7, 128);

    [LocalDatabaseFact]
    public async Task Ship_method_markup_writes_return_the_recorded_outcomes_and_rows()
    {
        var snapshot = new ResultSnapshot("CcShipMethodQueriesWrites");

        // Inserts: success paths, then every way the insert can fail.
        foreach (var (name, key, markup) in InsertCases(await LoadInputsAsync()))
        {
            await using var db = await LocalDatabase.OpenAsync();
            var data = await Inputs.LoadAsync(db);
            var queries = new CcShipMethodQueries(db.Dapper, db.Context);
            await snapshot.AddOutcomeAsync($"insert {name}", () => queries.InsertAsync(key, markup, data.Employee2, WrittenAt));
            snapshot.Add($"insert {name}: rows", await db.ReadRowsAsync(SelectRows, new { data.ClientA, data.ClientB }));
        }

        // Duplicates: the same key twice (NULL contract and real contract), and a key that differs only in case or spaces.
        await using (var db = await LocalDatabase.OpenAsync())
        {
            var data = await Inputs.LoadAsync(db);
            var queries = new CcShipMethodQueries(db.Dapper, db.Context);
            foreach (var (name, key) in new (string, CcShipMethodKey)[]
            {
                ("no contract", new(data.ClientA, string.Empty, data.Ship1)),
                ("no contract again", new(data.ClientA, string.Empty, data.Ship1)),
                ("contract", new(data.ClientA, data.ContractA1, data.Ship1)),
                ("contract again", new(data.ClientA, data.ContractA1, data.Ship1)),
                ("contract lower case", new(data.ClientA, data.ContractA1.ToLowerInvariant(), data.Ship1.ToLowerInvariant())),
                ("contract with trailing spaces", new(data.ClientA, data.ContractA1 + "  ", data.Ship1)),
            })
            {
                await snapshot.AddOutcomeAsync($"duplicate {name}", () => queries.InsertAsync(key, 3.5m, data.Employee1, WrittenAt));
            }

            snapshot.Add("duplicate: rows", await db.ReadRowsAsync(SelectRows, new { data.ClientA, data.ClientB }));
        }

        // Updates: the right rowversion, a stale one, wrong keys, key variants; a neighbouring row must not change.
        await using (var db = await LocalDatabase.OpenAsync())
        {
            var data = await Inputs.LoadAsync(db);
            await data.SeedAsync(db);
            var queries = new CcShipMethodQueries(db.Dapper, db.Context);
            var parameters = new { data.ClientA, data.ClientB };

            var noContract = await RowVersionAsync(db, data.ClientA, null, data.Ship1);
            await snapshot.AddOutcomeAsync("update no contract", () =>
                queries.UpdateMarkupAsync(new(data.ClientA, string.Empty, data.Ship1), 12.34m, noContract, data.Employee2, WrittenAt));
            snapshot.Add("update no contract: rows", await db.ReadRowsAsync(SelectRows, parameters));
            await snapshot.AddOutcomeAsync("update no contract with the old rowversion", () =>
                queries.UpdateMarkupAsync(new(data.ClientA, string.Empty, data.Ship1), 1m, noContract, data.Employee1, WrittenAt));

            var contract = await RowVersionAsync(db, data.ClientA, data.ContractA1, data.Ship1);
            await snapshot.AddOutcomeAsync("update contract lower case with trailing spaces", () =>
                queries.UpdateMarkupAsync(new(data.ClientA, data.ContractA1.ToLowerInvariant() + " ", data.Ship1.ToLowerInvariant() + " "), 999.99m, contract, data.Employee1, WrittenAt));
            snapshot.Add("update contract lower case: rows", await db.ReadRowsAsync(SelectRows, parameters));

            var other = await RowVersionAsync(db, data.ClientA, data.ContractA2, data.Ship2);
            await snapshot.AddOutcomeAsync("update with another row's rowversion", () =>
                queries.UpdateMarkupAsync(new(data.ClientA, data.ContractA1, data.Ship1), 5m, other, data.Employee1, WrittenAt));
            await snapshot.AddOutcomeAsync("update with an empty contract on a contract row", () =>
                queries.UpdateMarkupAsync(new(data.ClientA, string.Empty, data.Ship2), 5m, other, data.Employee1, WrittenAt));
            await snapshot.AddOutcomeAsync("update unknown client", () =>
                queries.UpdateMarkupAsync(new(-1, data.ContractA2, data.Ship2), 5m, other, data.Employee1, WrittenAt));
            await snapshot.AddOutcomeAsync("update with an empty rowversion", () =>
                queries.UpdateMarkupAsync(new(data.ClientA, data.ContractA2, data.Ship2), 5m, [], data.Employee1, WrittenAt));
            await snapshot.AddOutcomeAsync("update with a negative markup and rounding", () =>
                queries.UpdateMarkupAsync(new(data.ClientA, data.ContractA2, data.Ship2), -999.994m, other, data.Employee1, new DateTime(2022, 1, 2, 3, 4, 5, 999)));
            snapshot.Add("update negative markup: rows", await db.ReadRowsAsync(SelectRows, parameters));
            var negative = await RowVersionAsync(db, data.ClientA, data.ContractA2, data.Ship2);
            await snapshot.AddOutcomeAsync("update with a markup that does not fit", () =>
                queries.UpdateMarkupAsync(new(data.ClientA, data.ContractA2, data.Ship2), 1000m, negative, data.Employee1, WrittenAt));
            snapshot.Add("update markup that does not fit: rows", await db.ReadRowsAsync(SelectRows, parameters));
        }

        snapshot.Verify();
    }

    private static async Task<Inputs> LoadInputsAsync()
    {
        await using var db = await LocalDatabase.OpenAsync();
        return await Inputs.LoadAsync(db);
    }

    private static async Task<byte[]> RowVersionAsync(LocalDatabase db, int clientId, string? contractCd, string shipCd) =>
        (await db.QueryAsync<byte[]>(
            "SELECT [curr_timestamp] FROM [dbo].[cc_ship_method] WHERE [client_id] = @clientId AND ISNULL([contract_cd], '') = ISNULL(@contractCd, '') AND [ship_cd] = @shipCd;",
            new { clientId, contractCd, shipCd })).Single();

    private static IEnumerable<(string Name, CcShipMethodKey Key, decimal Markup)> InsertCases(Inputs data) =>
    [
        ("no contract", new(data.ClientA, string.Empty, data.Ship1), 1.5m),
        ("contract", new(data.ClientA, data.ContractA1, data.Ship1), 2.25m),
        ("contract lower case", new(data.ClientA, data.ContractA1.ToLowerInvariant(), data.Ship1.ToLowerInvariant()), 0m),
        ("contract with trailing spaces", new(data.ClientA, data.ContractA1 + "   ", data.Ship1 + " "), 10m),
        ("contract with a leading space", new(data.ClientA, " " + data.ContractA1, data.Ship1), 10m),
        ("blank contract", new(data.ClientA, " ", data.Ship1), 10m),
        ("contract longer than the column", new(data.ClientA, data.ContractA1 + new string(' ', 30), data.Ship1), 10m),
        ("shipping code longer than the column", new(data.ClientA, data.ContractA1, data.Ship1 + "XYZ"), 10m),
        ("short shipping code", new(data.ClientA, data.ContractA1, data.Ship1[..2]), 10m),
        ("maximum markup", new(data.ClientB, data.ContractB1, data.Ship3), 999.99m),
        ("minimum markup", new(data.ClientB, data.ContractB1, data.Ship3), -999.99m),
        ("markup rounding", new(data.ClientB, string.Empty, data.Ship3), 1.235m),
        ("markup that does not fit", new(data.ClientB, string.Empty, data.Ship3), 1000m),
        ("contract of another client", new(data.ClientA, data.ContractB1, data.Ship1), 1m),
        ("unknown contract", new(data.ClientA, "NO SUCH CONTRACT", data.Ship1), 1m),
        ("unknown shipping code", new(data.ClientA, string.Empty, "ZZ"), 1m),
        ("unknown client", new(-1, string.Empty, data.Ship1), 1m),
        ("null contract", new(data.ClientA, null!, data.Ship1), 1m),
    ];
}
