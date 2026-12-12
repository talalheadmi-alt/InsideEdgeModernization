using System.Data;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories.ScrollingReports;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// Every command of the Scrolling Reports screens (stored-procedure calls and the LINQ port of
/// SR_PendingCabinetAssemblies.sql), checked against Baselines/{QueryClass}.sql.txt, and the mapping of the legacy
/// procedure columns.
/// </summary>
public sealed class ScrollingReportsQueriesSqlTests
{
    [Fact]
    public async Task Critical_shipment_sql_matches_its_baseline()
    {
        var baseline = new SqlBaseline("CriticalShipmentQueries");

        await baseline.RunAsync("today", d => new CriticalShipmentQueries(d).GetTodayAsync(6668));
        await baseline.RunAsync("late", d => new CriticalShipmentQueries(d).GetLateAsync(6668));

        baseline.Verify();
    }

    [Fact]
    public async Task Open_staging_ticket_sql_matches_its_baseline()
    {
        var baseline = new SqlBaseline("OpenStagingTicketQueries");

        await baseline.RunAsync("tickets", d => new OpenStagingTicketQueries(d).GetTicketsAsync(6668));

        baseline.Verify();
    }

    [Fact]
    public async Task Pending_cabinet_assembly_sql_matches_its_baseline()
    {
        var baseline = new SqlBaseline("PendingCabinetAssemblyQueries");

        await baseline.RunAsync("search: every client", (d, c) => new PendingCabinetAssemblyQueries(c, d).SearchAsync(6668, 0, ""));
        await baseline.RunAsync("search: one client and contract", (d, c) => new PendingCabinetAssemblyQueries(c, d).SearchAsync(6668, 15, "C-15"));
        await baseline.RunAsync("contracts", (d, c) => new PendingCabinetAssemblyQueries(c, d).GetContractsAsync(15));
        await baseline.RunAsync("products", (d, c) => new PendingCabinetAssemblyQueries(c, d).GetProductsAsync(7001));

        baseline.Verify();
    }

    [Fact]
    public async Task Released_product_ticket_sql_matches_its_baseline()
    {
        var baseline = new SqlBaseline("ReleasedProductTicketQueries");

        await baseline.RunAsync("tickets", d => new ReleasedProductTicketQueries(d).GetTicketsAsync(6668));
        await baseline.RunAsync("picking tickets: released", d => new ReleasedProductTicketQueries(d).GetPickingTicketsAsync(6668, 0, "R"));
        await baseline.RunAsync("picking tickets: one", d => new ReleasedProductTicketQueries(d).GetPickingTicketsAsync(6668, 7001, "O"));
        await baseline.RunAsync("picking products", d => new ReleasedProductTicketQueries(d).GetPickingProductsAsync(6668, [7001, 7002], "R"));
        await baseline.RunAsync("bins", d => new ReleasedProductTicketQueries(d).GetBinLocationsAsync(6668, ["P1", "P2"]));
        await baseline.RunAsync("after 5 pm tickets", d => new ReleasedProductTicketQueries(d).GetAfter5PmTicketsAsync(6668));
        await baseline.RunAsync("after 5 pm products", d => new ReleasedProductTicketQueries(d).GetAfter5PmProductsAsync([7001, 7002]));
        await baseline.RunAsync("mark picked", d => new ReleasedProductTicketQueries(d).MarkPickedAsync([7001, 7002], 99), 1);

        baseline.Verify();
    }

    [Fact]
    public async Task Critical_shipments_read_the_legacy_columns()
    {
        var dapper = new RecordingDapperContext([SqlBaseline.Rows(new
        {
            order_num = 9001, ops_tkt_num = 7001, order_type = "Client", status_desc = "Released", staging_ind = "Y",
            ship_to_name = "SHIP TO   ", city_state = "Dallas, TX", ship_desc = "FEDEX", entered_dt = new DateTime(2026, 3, 1),
            due_dt = new DateTime(2026, 3, 10), Calculateddate = new DateTime(2026, 3, 9), dayslate = 1, escalation_ind = "E", hold_ind = "N",
        })]);

        var row = Assert.Single(await new CriticalShipmentQueries(dapper).GetLateAsync(6668));

        Assert.Equal((7001, 9001, "SHIP TO", new DateTime(2026, 3, 9), 1, "E"), (row.OpsTicketNumber, row.OrderNumber, row.ShipToName, row.CalculatedDate, row.DaysLate, row.EscalationIndicator));
    }

    [Fact]
    public async Task Open_staging_tickets_read_the_legacy_columns()
    {
        var dapper = new RecordingDapperContext([SqlBaseline.Rows(new
        {
            order_num = 9001, ops_tkt_num = (int?)null, due_date = "03/12/2026", hold_ind = "Y", status_desc = "Released", stagng_dt = "03/09/2026",
            ols_tkt_num = 8001, office_cd = "DAL", service_type_desc = "Staging", ClientContract = "5: C1", site_name = "SITE",
            site_details = "Dallas", ScheduledTo = "SMITH", scheduld_dt = "03/11/2026", escalation_ind = "E",
        })]);

        var row = Assert.Single(await new OpenStagingTicketQueries(dapper).GetTicketsAsync(6668));

        Assert.Equal((9001, (int?)null, "03/12/2026", "03/09/2026", 8001, "5: C1", "SMITH", "03/11/2026"), (row.OrderNumber, row.OpsTicketNumber, row.ProductDueDate, row.StagingDate, row.OlsTicketNumber, row.ClientContract, row.ScheduledTo, row.ScheduledDate));
    }

    [Fact]
    public async Task Picking_products_read_the_three_result_sets()
    {
        using var sets = new DataSet();
        sets.Tables.Add(SqlBaseline.Rows(new
        {
            ops_tkt_num = 7001, product_id = "P1", manuf_id = 7, product_desc = "Router", client_owned_ind = "Y", client_id = 5,
            client_contract_num = "C1", type_ind = "GS", qty_ord = 2, serial_ind = "Y", qty_qoh = 9,
        }));
        sets.Tables.Add(SqlBaseline.Rows(new { product_id = "P1", manuf_id = 7, prodt_int_comments = "Top shelf", comment_dt = new DateTime(2026, 3, 1) }));
        sets.Tables.Add(SqlBaseline.Rows(new { ops_tkt_num = 7001, product_id = "P1", manuf_id = 7, type_ind = "GS", client_owned_ind = "Y", serial_num = "SN-A      " }));

        var products = await new ReleasedProductTicketQueries(new RecordingDapperContext([sets])).GetPickingProductsAsync(6668, [7001], "R");

        var product = Assert.Single(products.Products);
        Assert.Equal((7001, "P1", 7, 5, "C1", "Y", 9), (product.OpsTicketNumber, product.ProductId, product.ManufacturerId, product.ClientId, product.ClientContractNumber, product.SerialIndicator, product.QuantityOnHand));
        Assert.Equal("Top shelf", Assert.Single(products.Comments).Comments);
        Assert.Equal("SN-A", Assert.Single(products.Serials).SerialNumber);
    }

    [Fact]
    public async Task Bins_read_client_0_and_an_empty_contract_when_not_set()
    {
        var dapper = new RecordingDapperContext([SqlBaseline.Rows(new
        {
            product_id = "P1", manuf_id = 7, client_id = (int?)null, client_contract_num = (string?)null, rack = "A", upright = (byte)12, shelf = "B",
        })]);

        var bin = Assert.Single(await new ReleasedProductTicketQueries(dapper).GetBinLocationsAsync(6668, ["P1"]));

        Assert.Equal(("P1", 7, 0, "", "A", 12, "B"), (bin.ProductId, bin.ManufacturerId, bin.ClientId, bin.ContractCode, bin.Rack, bin.Upright, bin.Shelf));
    }
}
