using Acuative.InsideEdge.Infrastructure.Persistence.Repositories.ScrollingReports;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// The legacy procedures of the Scrolling Reports screens on the local database: every read runs and its legacy column
/// names are found, and Mark Picked sets released tickets to Picked or, when one is no longer released, reports the
/// legacy concurrency error 50010 and changes nothing. Picked tickets of the busiest warehouse are released again first
/// (in the rolled-back transaction) so that there is something to pick.
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class ScrollingReportsQueriesDatabaseTests
{
    [LocalDatabaseFact]
    public async Task Procedure_reads_find_their_legacy_columns()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var (warehouse, tickets) = await ReleaseSomeTicketsAsync(db);

        var released = new ReleasedProductTicketQueries(db.Dapper);
        var grid = await released.GetTicketsAsync(warehouse);
        Assert.Contains(grid, row => tickets.Contains(row.OpsTicketNumber) && row.OrderNumber > 0);

        var picking = await released.GetPickingTicketsAsync(warehouse, 0, "R");
        Assert.Equal(tickets.Order(), picking.Select(row => row.OpsTicketNumber).Distinct().Order());
        Assert.All(picking, row => Assert.Equal("R", row.StatusCode));

        var products = await released.GetPickingProductsAsync(warehouse, tickets, "R");
        Assert.NotEmpty(products.Products);
        Assert.All(products.Products, row => Assert.Contains(row.OpsTicketNumber, tickets));
        Assert.All(products.Products, row => Assert.False(string.IsNullOrEmpty(row.ProductId)));

        var bins = await released.GetBinLocationsAsync(warehouse, [.. products.Products.Select(p => p.ProductId).Distinct()]);
        Assert.All(bins, bin => Assert.False(string.IsNullOrEmpty(bin.ProductId)));

        var after5Pm = await released.GetAfter5PmTicketsAsync(warehouse);
        Assert.Contains(after5Pm, row => tickets.Contains(row.OpsTicketNumber));
        var after5PmProducts = await released.GetAfter5PmProductsAsync(tickets);
        Assert.All(after5PmProducts, row => Assert.Contains(row.OpsTicketNumber, tickets));

        var critical = new CriticalShipmentQueries(db.Dapper);
        Assert.All(await critical.GetTodayAsync(warehouse), row => Assert.True(row.OpsTicketNumber > 0));
        Assert.All(await critical.GetLateAsync(warehouse), row => Assert.True(row.OpsTicketNumber > 0 && row.CalculatedDate is not null));

        Assert.All(await new OpenStagingTicketQueries(db.Dapper).GetTicketsAsync(warehouse), row => Assert.True(row.OlsTicketNumber > 0));

        var cabinets = new PendingCabinetAssemblyQueries(db.Context, db.Dapper);
        var client = (await db.QueryAsync<int>("SELECT TOP (1) client_id FROM client_contract cc WHERE EXISTS (SELECT 1 FROM client c WHERE c.client_id = cc.client_id AND c.active_ind = 'Y') ORDER BY client_id;")).Single();
        Assert.All(await cabinets.GetContractsAsync(client), contract => Assert.Equal(client, contract.ClientId));
        var viewProducts = await cabinets.GetProductsAsync(tickets[0]);
        Assert.NotEmpty(viewProducts);
        Assert.All(viewProducts, row => Assert.False(string.IsNullOrEmpty(row.ProductId)));
    }

    [LocalDatabaseFact]
    public async Task Mark_picked_picks_released_tickets()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var (_, tickets) = await ReleaseSomeTicketsAsync(db);

        Assert.True(await new ReleasedProductTicketQueries(db.Dapper).MarkPickedAsync(tickets, 11005));

        Assert.All(await StatusesAsync(db, tickets), status => Assert.Equal("P", status));
    }

    [LocalDatabaseFact]
    public async Task Mark_picked_reports_a_ticket_no_longer_released_and_changes_nothing()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var (_, tickets) = await ReleaseSomeTicketsAsync(db);
        var picked = (await db.QueryAsync<int>("SELECT TOP (1) ops_tkt_num FROM order_product WHERE status_cd = 'P' ORDER BY ops_tkt_num;")).Single();

        Assert.False(await new ReleasedProductTicketQueries(db.Dapper).MarkPickedAsync([.. tickets, picked], 11005));

        Assert.All(await StatusesAsync(db, tickets), status => Assert.Equal("R", status));
    }

    /// <summary>Releases again the three latest picked tickets of the warehouse with the most picked tickets.</summary>
    private static async Task<(int Warehouse, List<int> Tickets)> ReleaseSomeTicketsAsync(LocalDatabase db)
    {
        var warehouse = (await db.QueryAsync<int>(
            "SELECT TOP (1) whse_id FROM order_product WHERE status_cd = 'P' GROUP BY whse_id ORDER BY COUNT(*) DESC;")).Single();
        var tickets = (await db.QueryAsync<int>(
            "SELECT TOP (3) op.ops_tkt_num FROM order_product op WHERE op.status_cd = 'P' AND op.whse_id = @warehouse " +
            "AND EXISTS (SELECT 1 FROM order_prod_seg s WHERE s.ops_tkt_num = op.ops_tkt_num) ORDER BY op.ops_tkt_num DESC;",
            new { warehouse })).ToList();
        Assert.NotEmpty(tickets);
        await db.ExecuteAsync("UPDATE order_product SET status_cd = 'R' WHERE ops_tkt_num IN @tickets;", new { tickets });
        return (warehouse, tickets);
    }

    private static async Task<IReadOnlyList<string>> StatusesAsync(LocalDatabase db, List<int> tickets) =>
        [.. (await db.QueryAsync<string>("SELECT status_cd FROM order_product WHERE ops_tkt_num IN @tickets;", new { tickets })).Select(s => s.TrimEnd())];
}
