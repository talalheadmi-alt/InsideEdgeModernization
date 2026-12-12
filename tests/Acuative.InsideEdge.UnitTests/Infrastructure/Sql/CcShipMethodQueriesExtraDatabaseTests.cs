using System.Text.Json;
using System.Text.Json.Nodes;
using Acuative.InsideEdge.Application.Setup.Shipping.Contracts;
using Acuative.InsideEdge.Application.Setup.Shipping.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Shipping.Queries;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Shipping.Repositories;
using Acuative.InsideEdge.SharedKernel.Paging;
using Microsoft.Data.SqlClient;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// The reads of the Ship Method Markup screen that <see cref="CcShipMethodQueriesDatabaseTests"/> cannot reach:
/// dbo.cc_ship_method is empty in the local copy, so markup rows (NULL and real contracts) are added inside the test
/// transaction, which is always rolled back. Inputs come from plain lookups; rowversions are replaced before recording.
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class CcShipMethodQueriesExtraDatabaseTests
{
    private static readonly string[] SortKeys = ["clientId", "contractCd", "shipCd", "markupPct", "lastUpdateUserId", "lastUpdateDt", "clientName"];

    [LocalDatabaseFact]
    public async Task Ship_method_markup_reads_of_added_rows_return_the_recorded_rows()
    {
        var snapshot = new ResultSnapshot("CcShipMethodQueriesExtra");

        await using (var db = await LocalDatabase.OpenAsync())
        {
            var data = await Inputs.LoadAsync(db);
            await data.SeedAsync(db);
            var queries = new CcShipMethodQueries(db.Dapper, db.Context);
            var repository = new CcShipMethodReadRepository(db.Context, db.Dapper);

            foreach (var key in data.Keys())
            {
                snapshot.Add($"exists {Describe(key)}", await Outcome(() => queries.ExistsAsync(key)));
                snapshot.Add($"row {Describe(key)}", await Outcome(() => repository.GetByKeyAsync<CcShipMethodDto>([key.ClientId, key.ContractCd, key.ShipCd])));
            }

            snapshot.Add("exists with a null contract", await Outcome(() => queries.ExistsAsync(new CcShipMethodKey(data.ClientA, null!, data.Ship1))));
            snapshot.Add("row with a null contract value", await Outcome(() => repository.GetByKeyAsync<CcShipMethodDto>([data.ClientA, null!, data.Ship1])));
            snapshot.Add("row with a null shipping code value", await Outcome(() => repository.GetByKeyAsync<CcShipMethodDto>([data.ClientA, string.Empty, null!])));
            snapshot.Add("row with the client id as text", await Outcome(() => repository.GetByKeyAsync<CcShipMethodDto>([data.ClientA.ToString(System.Globalization.CultureInfo.InvariantCulture), data.ContractA1, data.Ship1])));
            snapshot.Add("row with the client id as long", await Outcome(() => repository.GetByKeyAsync<CcShipMethodDto>([(long)data.ClientB, string.Empty, data.Ship2])));
            snapshot.Add("row with two key values", await Outcome(() => repository.GetByKeyAsync<CcShipMethodDto>([data.ClientA, data.Ship1])));

            snapshot.Add("page", await Page(repository, new PageRequest()));
            snapshot.Add("page active only", await Page(repository, new PageRequest { ActiveOnly = true }));
            snapshot.Add("page search contract", await Page(repository, new PageRequest { Search = data.ContractA1 }));
            snapshot.Add("page filter client", await Page(repository, new PageRequest { Filters = new Dictionary<string, string> { ["clientId"] = data.ClientB.ToString(System.Globalization.CultureInfo.InvariantCulture) } }));
            foreach (var size in new[] { 1, 2, 3 })
            {
                for (var page = 1; page <= 6 / size + 1; page++)
                {
                    snapshot.Add($"page {page} of {size}", await Page(repository, new PageRequest { Page = page, PageSize = size }));
                }
            }

            foreach (var sortKey in SortKeys)
            {
                snapshot.Add($"page by {sortKey}", await Page(repository, new PageRequest { SortBy = sortKey }));
                snapshot.Add($"page by {sortKey} descending", await Page(repository, new PageRequest { SortBy = sortKey, SortDescending = true }));
            }

            foreach (var clientId in new[] { data.ClientA, data.ClientB, data.InactiveClient, data.ClientWithoutContracts, 0, -1 })
            {
                snapshot.Add($"client {clientId} exists", await Outcome(() => queries.ClientExistsAsync(clientId)));
            }

            foreach (var (clientId, contract) in data.ContractChecks())
            {
                snapshot.Add($"contract {clientId} [{contract}] exists", await Outcome(() => queries.ContractExistsAsync(clientId, contract)));
            }

            foreach (var clientId in new[] { data.ClientA, data.ClientB, data.InactiveClient, data.ClientWithoutContracts, -1 })
            {
                snapshot.Add($"contracts of {clientId}", await Outcome(() => queries.GetContractsAsync(clientId)));
            }
        }

        // Client names with spaces around them and a contract name that is NULL (both only inside the rolled-back transaction).
        await using (var db = await LocalDatabase.OpenAsync())
        {
            var data = await Inputs.LoadAsync(db);
            await data.SeedAsync(db);
            await db.Dapper.ExecuteAsync(
                "UPDATE [dbo].[client] SET [client_name] = '  Spaced client  ' WHERE [client_id] = @ClientA; " +
                "UPDATE [dbo].[client] SET [client_name] = '' WHERE [client_id] = @ClientB; " +
                "UPDATE [dbo].[client_contract] SET [contract_name] = NULL WHERE [client_id] = @ClientA AND [contract_cd] = @ContractA2;",
                new { data.ClientA, data.ClientB, data.ContractA2 });
            var queries = new CcShipMethodQueries(db.Dapper, db.Context);
            var repository = new CcShipMethodReadRepository(db.Context, db.Dapper);

            snapshot.Add("spaced names: clients", await Outcome(async () =>
                (await queries.GetClientsAsync()).Where(c => c.ClientId == data.ClientA || c.ClientId == data.ClientB).ToList()));
            snapshot.Add("spaced names: contracts of A", await Outcome(() => queries.GetContractsAsync(data.ClientA)));
            snapshot.Add("spaced names: contracts of B", await Outcome(() => queries.GetContractsAsync(data.ClientB)));
            snapshot.Add("spaced names: page", await Page(repository, new PageRequest()));
            snapshot.Add("spaced names: row", await Outcome(() => repository.GetByKeyAsync<CcShipMethodDto>([data.ClientA, data.ContractA2, data.Ship2])));
        }

        snapshot.Verify();
    }

    private static string Describe(CcShipMethodKey key) => $"{key.ClientId} [{key.ContractCd}] [{key.ShipCd}]";

    private static async Task<JsonNode?> Page(CcShipMethodReadRepository repository, PageRequest request) =>
        await Outcome(async () =>
        {
            var page = await repository.GetPageAsync<CcShipMethodDto>(request);
            return page.IsSuccess ? (object)page.Value : page.Error;
        });

    /// <summary>The result of a read with its rowversions replaced, or how it fails.</summary>
    internal static async Task<JsonNode?> Outcome<T>(Func<Task<T>> read)
    {
        try
        {
            var node = JsonSerializer.SerializeToNode(await read());
            Scrub(node);
            return node;
        }
        catch (SqlException exception)
        {
            return JsonSerializer.SerializeToNode(new { SqlError = exception.Number });
        }
        catch (Exception exception)
        {
            return JsonSerializer.SerializeToNode(new { Exception = exception.GetType().Name, exception.Message });
        }
    }

    private static void Scrub(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject item:
                foreach (var name in item.Select(p => p.Key).ToList())
                {
                    if (name == "RowVersion" && item[name] is JsonValue value && value.TryGetValue<string>(out var text) && text.Length > 0)
                    {
                        item[name] = "rowversion";
                    }
                    else
                    {
                        Scrub(item[name]);
                    }
                }

                break;
            case JsonArray list:
                foreach (var element in list)
                {
                    Scrub(element);
                }

                break;
        }
    }

    /// <summary>Clients, contracts, shipping methods and employees picked from the data by plain lookups.</summary>
    internal sealed record Inputs(
        int ClientA, string ContractA1, string ContractA2, int ClientB, string ContractB1, int InactiveClient, string InactiveContract,
        int ClientWithoutContracts, string Ship1, string Ship2, string Ship3, string UnusedShip, int Employee1, int Employee2)
    {
        public static readonly DateTime UpdatedAt = new(2019, 5, 6, 7, 8, 9, 123);

        public static async Task<Inputs> LoadAsync(LocalDatabase db)
        {
            var clients = await db.QueryAsync<int>(
                "SELECT TOP (2) c.[client_id] FROM [dbo].[client] c WHERE c.[active_ind] = 'Y' " +
                "AND (SELECT COUNT(*) FROM [dbo].[client_contract] x WHERE x.[client_id] = c.[client_id]) BETWEEN 2 AND 5 ORDER BY c.[client_id];");
            var contractsA = await db.QueryAsync<string>(
                "SELECT TOP (2) RTRIM([contract_cd]) FROM [dbo].[client_contract] WHERE [client_id] = @id ORDER BY [contract_cd];", new { id = clients[0] });
            var contractB = (await db.QueryAsync<string>(
                "SELECT TOP (1) RTRIM([contract_cd]) FROM [dbo].[client_contract] WHERE [client_id] = @id ORDER BY [contract_cd];", new { id = clients[1] })).Single();
            var inactive = (await db.QueryAsync<(int ClientId, string ContractCd)>(
                "SELECT TOP (1) c.[client_id], RTRIM(x.[contract_cd]) FROM [dbo].[client] c JOIN [dbo].[client_contract] x ON x.[client_id] = c.[client_id] " +
                "WHERE c.[active_ind] <> 'Y' ORDER BY c.[client_id], x.[contract_cd];")).Single();
            var withoutContracts = (await db.QueryAsync<int>(
                "SELECT TOP (1) c.[client_id] FROM [dbo].[client] c WHERE c.[active_ind] = 'Y' " +
                "AND NOT EXISTS (SELECT 1 FROM [dbo].[client_contract] x WHERE x.[client_id] = c.[client_id]) ORDER BY c.[client_id];")).Single();
            var ships = await db.QueryAsync<string>("SELECT TOP (4) RTRIM([ship_cd]) FROM [dbo].[ship_method] ORDER BY [ship_cd];");
            var employees = await db.QueryAsync<int>("SELECT TOP (2) [emp_id] FROM [dbo].[employee] ORDER BY [emp_id];");
            return new Inputs(
                clients[0], contractsA[0], contractsA[1], clients[1], contractB, inactive.ClientId, inactive.ContractCd, withoutContracts,
                ships[0], ships[1], ships[2], ships[3], employees[0], employees[1]);
        }

        /// <summary>Five markup rows: NULL and real contracts, an unknown last updater (0), the decimal(5,2) extremes.</summary>
        public Task SeedAsync(LocalDatabase db) => db.Dapper.ExecuteAsync(
            "INSERT INTO [dbo].[cc_ship_method] ([client_id], [contract_cd], [ship_cd], [markup_pct], [last_update_userid], [last_update_dt]) VALUES " +
            "(@ClientA, NULL, @Ship1, 1.50, @Employee1, @UpdatedAt), " +
            "(@ClientA, @ContractA1, @Ship1, 2.25, @Employee2, @UpdatedAt), " +
            "(@ClientA, @ContractA2, @Ship2, 0.00, 0, @UpdatedAt), " +
            "(@ClientB, NULL, @Ship2, 999.99, @Employee1, @UpdatedAt), " +
            "(@ClientB, @ContractB1, @Ship3, -5.10, @Employee1, DATEADD(day, 1, @UpdatedAt));",
            new { ClientA, ContractA1, ContractA2, ClientB, ContractB1, Ship1, Ship2, Ship3, Employee1, Employee2, UpdatedAt });

        /// <summary>Every seeded key, then variants: case, trailing and leading spaces, missing rows, unknown values.</summary>
        public IEnumerable<CcShipMethodKey> Keys() =>
        [
            new(ClientA, string.Empty, Ship1),
            new(ClientA, ContractA1, Ship1),
            new(ClientA, ContractA2, Ship2),
            new(ClientB, string.Empty, Ship2),
            new(ClientB, ContractB1, Ship3),
            new(ClientA, ContractA1.ToLowerInvariant(), Ship1.ToLowerInvariant()),
            new(ClientA, ContractA1 + "  ", Ship1 + " "),
            new(ClientA, " " + ContractA1, Ship1),
            new(ClientA, ContractA1, " " + Ship1),
            new(ClientA, " ", Ship1),
            new(ClientA, string.Empty, Ship2),
            new(ClientA, ContractA1, Ship2),
            new(ClientA, ContractB1, Ship3),
            new(ClientB, ContractB1, UnusedShip),
            new(-1, string.Empty, Ship1),
            new(ClientA, "NO SUCH CONTRACT", "ZZ"),
            new(ClientA, ContractA1 + new string('X', 20), Ship1 + "XX"),
        ];

        public IEnumerable<(int ClientId, string ContractCd)> ContractChecks() =>
        [
            (ClientA, ContractA1),
            (ClientA, ContractA2),
            (ClientA, ContractA1.ToLowerInvariant()),
            (ClientA, ContractA1 + " "),
            (ClientA, " " + ContractA1),
            (ClientA, string.Empty),
            (ClientA, ContractB1),
            (ClientB, ContractB1),
            (InactiveClient, InactiveContract),
            (ClientWithoutContracts, ContractA1),
            (-1, ContractA1),
            (ClientA, ContractA1 + new string(' ', 20)),
            (ClientA, ContractA1[..^1] + "%"),
        ];
    }
}
