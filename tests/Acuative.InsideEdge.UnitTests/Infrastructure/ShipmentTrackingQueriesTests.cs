using Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Utilities;
using Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

namespace Acuative.InsideEdge.UnitTests.Infrastructure;

/// <summary>The usp_track_get_ticket_airbills columns as the Shipment Tracking grid shows them (legacy ShipmentTracking.xaml bindings).</summary>
public sealed class ShipmentTrackingQueriesTests
{
    [Fact]
    public async Task A_search_row_holds_every_column_of_the_legacy_grid()
    {
        var dapper = new RecordingDapperContext([SqlBaseline.Rows(new
        {
            client = "15 ACME",
            contract_cd = "C-15",
            ops_tkt_num = 7001,
            order_num = 500,
            site_name = "Main",
            store_num = "S-12           ",
            ship_cd = "FE2",
            ship_desc = "FedEx 2 Day",
            city = "DALLAS, TX",
            airbill_num = "794600000001            ",
            last_update_dt = new DateTime(2026, 5, 4, 12, 0, 0),
            ship_dt = new DateTime(2026, 5, 2),
            due_dt = new DateTime(2026, 5, 5),
            estimated_delivery_dt = new DateTime(2026, 5, 4, 17, 0, 0),
            current_status = "Delivered",
            is_track = "NO",
            last_event_dt = new DateTime(2026, 5, 4, 10, 15, 0),
            exception_cd = "SUCCESS",
            exception_message = "Request was successfully processed.",
            delivery_location = "Front desk",
            last_location = "DALLAS TX",
            delivery_attempts = 1,
            delivery_signature_name = "J.SMITH",
            carrier = "FED",
        })]);

        var row = Assert.Single(await new ShipmentTrackingQueries(dapper).SearchAsync("FED", new DateTime(2026, 5, 1), new DateTime(2026, 5, 31), 0, 0, "0", false));

        Assert.Equal((7001, 500, "15 ACME", "C-15"), (row.TicketNumber, row.OrderNumber, row.Client, row.ContractCode));
        Assert.Equal(("Main", "S-12", "DALLAS, TX"), (row.SiteName, row.StoreNumber, row.City));
        Assert.Equal(("794600000001", "FE2", "FedEx 2 Day"), (row.TrackingNumber, row.ShipCode, row.ShipDescription));
        Assert.Equal((new DateTime(2026, 5, 2), new DateTime(2026, 5, 5)), (row.ShipDate, row.DueDate));
        Assert.Equal(("Delivered", "NO", "FED"), (row.CurrentStatus, row.TrackIt, row.CarrierCode));
        Assert.Equal((new DateTime(2026, 5, 4, 10, 15, 0), "DALLAS TX"), (row.StatusDate, row.LastLocation));
        Assert.Equal((new DateTime(2026, 5, 4, 17, 0, 0), "Front desk", "J.SMITH"), (row.EstimatedDeliveryDate, row.DeliveryLocation, row.SignatureName));
        Assert.Equal(new DateTime(2026, 5, 4, 12, 0, 0), row.LastUpdateDate);
        Assert.Equal(("SUCCESS", "Request was successfully processed.", 1), (row.ExceptionCode, row.Notes, row.DeliveryAttempts));
    }
}
