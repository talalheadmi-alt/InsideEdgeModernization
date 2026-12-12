using System.Text.Json.Nodes;
using Acuative.InsideEdge.Application.Setup.AutomatedReports.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.AutomatedReports.Repositories;
using Acuative.InsideEdge.SharedKernel.Paging;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// The client names the automated report lists show (ClientNames.LoadAsync through the inventory and receiving read
/// repositories). Both tables are empty in the local copy, so rows are added inside the test transaction, which is always
/// rolled back; one client name gets spaces around it there. Record ids are identity values and are left out.
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class ClientNamesExtraDatabaseTests
{
    private static readonly DateTime UpdatedAt = new(2018, 2, 3, 4, 5, 6, 7);

    [LocalDatabaseFact]
    public async Task Automated_report_lists_return_the_recorded_client_names()
    {
        var snapshot = new ResultSnapshot("ClientNamesExtra");
        await using var db = await LocalDatabase.OpenAsync();

        var clients = await db.QueryAsync<int>(
            "SELECT [client_id] FROM (SELECT TOP (2) [client_id] FROM [dbo].[client] WHERE [active_ind] = 'Y' ORDER BY [client_id]) a " +
            "UNION SELECT [client_id] FROM (SELECT TOP (1) [client_id] FROM [dbo].[client] WHERE [active_ind] <> 'Y' ORDER BY [client_id]) i " +
            "ORDER BY [client_id];");
        var employees = await db.QueryAsync<int>("SELECT TOP (2) [emp_id] FROM [dbo].[employee] ORDER BY [emp_id];");
        Assert.Equal(3, clients.Count);

        var inventoryIds = new List<int>();
        var receivingIds = new List<int>();
        for (var i = 0; i < 4; i++)
        {
            var clientId = clients[i % clients.Count];
            var employeeId = employees[i % employees.Count];
            inventoryIds.Add((await db.QueryAsync<int>(
                "INSERT INTO [dbo].[cc_rpt_client_inventory] ([client_id], [contract_cd], [to_email], [rpt_freq], [rpt_format], [last_update_userid], [active_ind], [last_update_dt]) " +
                "OUTPUT inserted.[record_id] VALUES (@clientId, @contract, 'inventory@example.com', 'W', 'PDF', @employeeId, 'Y', @UpdatedAt);",
                new { clientId, contract = $"C{i}", employeeId, UpdatedAt })).Single());
            receivingIds.Add((await db.QueryAsync<int>(
                "INSERT INTO [dbo].[cc_rpt_client_receiving] ([client_id], [contract_cd], [to_email], [rpt_freq], [rpt_format], [last_update_userid], [active_ind], [last_update_dt]) " +
                "OUTPUT inserted.[record_id] VALUES (@clientId, @contract, 'receiving@example.com', 'D', 'XLS', @employeeId, 'Y', @UpdatedAt);",
                new { clientId, contract = $"C{i}", employeeId, UpdatedAt })).Single());
        }

        var inventory = new CcRptClientInventoryReadRepository(db.Context, db.Dapper);
        var receiving = new CcRptClientReceivingReadRepository(db.Context, db.Dapper);

        await RecordAsync("names as stored");

        await db.Dapper.ExecuteAsync(
            "UPDATE [dbo].[client] SET [client_name] = '  Spaced client  ' WHERE [client_id] = @first; " +
            "UPDATE [dbo].[client] SET [client_name] = '' WHERE [client_id] = @second;",
            new { first = clients[0], second = clients[1] });
        await RecordAsync("spaced and empty names");

        snapshot.Verify();

        async Task RecordAsync(string stage)
        {
            snapshot.Add($"{stage}: inventory page", await Page(() => inventory.GetPageAsync<CcRptClientInventoryDto>(new PageRequest())));
            snapshot.Add($"{stage}: inventory page 2 of 3", await Page(() => inventory.GetPageAsync<CcRptClientInventoryDto>(new PageRequest { Page = 2, PageSize = 3 })));
            snapshot.Add($"{stage}: inventory page 3 of 3", await Page(() => inventory.GetPageAsync<CcRptClientInventoryDto>(new PageRequest { Page = 3, PageSize = 3 })));
            snapshot.Add($"{stage}: receiving page", await Page(() => receiving.GetPageAsync<CcRptClientReceivingDto>(new PageRequest())));
            snapshot.Add($"{stage}: receiving page by client descending", await Page(() => receiving.GetPageAsync<CcRptClientReceivingDto>(new PageRequest { SortBy = "clientId", SortDescending = true })));
            for (var i = 0; i < inventoryIds.Count; i++)
            {
                var inventoryId = inventoryIds[i];
                var receivingId = receivingIds[i];
                snapshot.Add($"{stage}: inventory row {i}", Strip(await CcShipMethodQueriesExtraDatabaseTests.Outcome(() => inventory.GetByKeyAsync<CcRptClientInventoryDto>([inventoryId]))));
                snapshot.Add($"{stage}: receiving row {i}", Strip(await CcShipMethodQueriesExtraDatabaseTests.Outcome(() => receiving.GetByKeyAsync<CcRptClientReceivingDto>([receivingId]))));
            }

            snapshot.Add($"{stage}: inventory unknown row", await CcShipMethodQueriesExtraDatabaseTests.Outcome(() => inventory.GetByKeyAsync<CcRptClientInventoryDto>([-1])));
        }
    }

    private static async Task<JsonNode?> Page<T>(Func<Task<Acuative.InsideEdge.SharedKernel.Results.Result<PagedResult<T>>>> read) =>
        Strip(await CcShipMethodQueriesExtraDatabaseTests.Outcome(async () =>
        {
            var page = await read();
            return page.IsSuccess ? (object)page.Value : page.Error;
        }));

    /// <summary>Removes the identity record ids (they change from run to run).</summary>
    private static JsonNode? Strip(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject item:
                item.Remove("RecordId");
                foreach (var child in item.Select(p => p.Value).ToList())
                {
                    Strip(child);
                }

                break;
            case JsonArray list:
                foreach (var element in list)
                {
                    Strip(element);
                }

                break;
        }

        return node;
    }
}
