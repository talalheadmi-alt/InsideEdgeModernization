using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.ScrollingReports;
using Acuative.InsideEdge.Application.ScrollingReports.Contracts;
using Acuative.InsideEdge.Application.ScrollingReports.Services;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Results;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.UnitTests.Application.ScrollingReports;

/// <summary>
/// Legacy ScrollingReport\ReleasedProductTickets with TicketComponent and RptPickingTkt.rdlc / RptAfter5PM.rdlc: the
/// grid, Print Picking Tickets (released tickets set to Picked, one picking ticket each), Reprint (one ticket, its
/// current status, nothing changed) and the 5:00 PM report. Now is 10 March 2026 09:30.
/// </summary>
public sealed class ReleasedProductTicketServiceTests
{
    private const int User = 501;
    private const int Warehouse = 6668;
    private static readonly DateTime Now = new(2026, 3, 10, 9, 30, 0);

    private readonly FakeReleasedProductTicketDb _db = new();
    private readonly FakeWarehouseQueries _warehouses = new();
    private readonly FakeOperationPermissions _permissions = new();
    private readonly ScrollingReportOptions _options = new();

    public ReleasedProductTicketServiceTests() =>
        _warehouses.ParentWarehouses.Add(new ParentWarehouseOption(Warehouse, "DALLAS", "1 Main", "Dallas", "TX", "75001"));

    private ReleasedProductTicketService Service(int? user = User) =>
        new(_db, _db, _warehouses, _permissions, new FakeCurrentUser(user), Options.Create(_options), new FixedTimeProvider(new DateTimeOffset(Now, TimeSpan.Zero)));

    private static PickingTicketRow Ticket(
        int ticket = 100, string status = "R", string? orderType = "Client", string? staging = "N", string? stagingStatus = null) =>
        new(ticket, 9000 + ticket, status, new DateTime(2026, 3, 12), orderType, "ACME", "Contract one", "ACME CORP",
            "1 Client St", null, "Plano", "TX", "75023", "2145550100", "(###) ###-####", "Bill Attn",
            "STORE 5", "5 Ship St", "Suite 2", "Austin", "TX", "73301", "Ship Contact", "5125550100", "(###) ###-####",
            "FEDEX GROUND", staging, stagingStatus, "S-5", "SITE5", "REF5", "PO5", "Jane", "Doe", "Handle with care");

    private static PickingProductRow Product(
        int ticket = 100, string product = "P1", int manuf = 7, string clientOwned = "N", int? client = null, string? contract = null,
        string type = "GS", int quantity = 2, string serial = "N") =>
        new(ticket, product, manuf, "Router", clientOwned, client, contract, type, quantity, serial, 15);

    private static string[] Errors<T>(Result<T> result, string field = "warehouseId")
    {
        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        return result.Error.ValidationErrors![field];
    }

    // ---- Options and grid ----

    [Fact]
    public async Task Options_use_the_released_refresh_operation_and_interval()
    {
        _options.ReleasedProductTicketsRefreshSeconds = 300;
        _permissions.Operations[(LegacyMenus.ReleasedProductTickets, LegacyMenus.ReleasedProductTicketsRefreshOperation)] = PermissionLevel.Update;

        var options = await Service().GetOptionsAsync();

        Assert.Equal((300, true), (options.RefreshSeconds, options.CanStopRefresh));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    public async Task Every_action_needs_a_warehouse(int? warehouse)
    {
        Assert.Equal(["Please select Warehouse."], Errors(await Service().GetAsync(warehouse)));
        Assert.Equal(["Please select Warehouse."], Errors(await Service().PrintPickingTicketsAsync(new(warehouse))));
        Assert.Equal(["Please select Warehouse."], Errors(await Service().ReprintAsync(warehouse, 100)));
        Assert.Equal(["Please select Warehouse."], Errors(await Service().GetAfter5PmReportAsync(warehouse)));
        Assert.Empty(_db.Calls);
    }

    [Fact]
    public async Task Grid_maps_stage_due_date_and_escalation()
    {
        _db.Tickets.Add(new ReleasedProductTicketRow(9100, 100, "2145550100", "5: C1", "SITE", "Dallas, TX", "Released", "FEDEX", Now.AddDays(-1), "03/12/2026", "Y", "E", "(###) ###-####"));
        _db.Tickets.Add(new ReleasedProductTicketRow(9101, 101, null, null, "SITE", null, "Picked", null, null, null, "N", null, null));

        var rows = (await Service().GetAsync(Warehouse)).Value.Rows;

        Assert.Equal(("Yes", new DateTime(2026, 3, 12), true, "(###) ###-####"), (rows[0].Stage, rows[0].DueDate, rows[0].Escalated, rows[0].PhoneMask));
        Assert.Equal(("No", (DateTime?)null, false), (rows[1].Stage, rows[1].DueDate, rows[1].Escalated));
        Assert.Equal([$"tickets {Warehouse}"], _db.Calls);
    }

    // ---- Print Picking Tickets ----

    [Fact]
    public async Task Print_needs_a_signed_in_user()
    {
        var result = await Service(user: null).PrintPickingTicketsAsync(new(Warehouse));

        Assert.Equal(ErrorType.Unauthorized, result.Error.Type);
        Assert.Empty(_db.Calls);
    }

    [Fact]
    public async Task Print_with_nothing_released_returns_no_ticket_and_changes_nothing()
    {
        var result = await Service().PrintPickingTicketsAsync(new(Warehouse));

        Assert.Empty(result.Value);
        Assert.Equal([$"picking {Warehouse} 0 R"], _db.Calls);
    }

    [Fact]
    public async Task Print_reads_the_released_tickets_marks_them_picked_and_reads_the_bins()
    {
        _db.PickingTickets.AddRange([Ticket(100), Ticket(101)]);
        _db.Products.AddRange([Product(100, "P1"), Product(101, "P2"), Product(101, "P1")]);

        var tickets = (await Service().PrintPickingTicketsAsync(new(Warehouse))).Value;

        Assert.Equal([100, 101], tickets.Select(t => t.TicketNumber));
        Assert.Equal(
            [$"picking {Warehouse} 0 R", $"products {Warehouse} 100,101 R", "pick 100,101", $"bins {Warehouse} P1,P2"],
            _db.Calls);
        Assert.Equal(User, Assert.Single(_db.Picks).UserId);
    }

    [Fact]
    public async Task Print_reports_a_ticket_changed_meanwhile()
    {
        _db.PickingTickets.Add(Ticket());
        _db.PickSucceeds = false;

        var result = await Service().PrintPickingTicketsAsync(new(Warehouse));

        Assert.Equal(ErrorType.Conflict, result.Error.Type);
        Assert.Equal("The data has been updated by other user.Please reload the data.", result.Error.Message);
        Assert.DoesNotContain(_db.Calls, call => call.StartsWith("bins", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Picking_ticket_header_follows_the_legacy_report()
    {
        _db.PickingTickets.Add(Ticket());

        var ticket = Assert.Single((await Service().PrintPickingTicketsAsync(new(Warehouse))).Value);

        Assert.Equal(Now, ticket.PrintedAt);
        Assert.Equal("Jane Doe", ticket.AcuativeContact);
        Assert.Equal("FEDEX GROUND FROM DALLAS", ticket.ShipVia);
        Assert.Equal(("Customer:", true), (ticket.CustomerCaption, ticket.ShowClientContract));
        Assert.Equal(("ACME CORP", "1 Client St", "Bill Attn", "2145550100"), (ticket.Customer.Name, ticket.Customer.Address1, ticket.Customer.Contact, ticket.Customer.Phone));
        Assert.Equal(("STORE 5", "Suite 2", "Ship Contact", "(###) ###-####"), (ticket.ShipTo.Name, ticket.ShipTo.Address2, ticket.ShipTo.Contact, ticket.ShipTo.PhoneMask));
        Assert.Equal(("SITE5", "REF5", "S-5", "PO5"), (ticket.SiteCode, ticket.ReferenceNumber, ticket.StoreNumber, ticket.PoNumber));
        Assert.Null(ticket.StagingNote);
    }

    [Theory]
    [InlineData("Vendor", "Vendor:", false)]
    [InlineData("Tech", "Employee:", false)]
    [InlineData("Client", "Customer:", true)]
    [InlineData("Other", null, false)]
    public async Task Picking_ticket_customer_caption_follows_the_order_type(string orderType, string? caption, bool showContract)
    {
        _db.PickingTickets.Add(Ticket(orderType: orderType));

        var ticket = Assert.Single((await Service().PrintPickingTicketsAsync(new(Warehouse))).Value);

        Assert.Equal((caption, showContract), (ticket.CustomerCaption, ticket.ShowClientContract));
    }

    [Theory]
    [InlineData("Y", "O", " THIS EQUIPMENT IS TO BE STAGED. PLEASE BRING TO THE TEST ROOM.")]
    [InlineData("Y", "R", " THIS TICKET IS BEING PICKED! ")]
    [InlineData("Y", "S", " STAGING COMPLETE. PLEASE RETRIEVE EQUIPMENT FROM THE STAGED RACK.")]
    [InlineData("N", "S", null)]
    [InlineData("Y", "X", null)]
    public async Task Picking_ticket_staging_note_follows_the_staging_status(string staging, string status, string? note)
    {
        _db.PickingTickets.Add(Ticket(staging: staging, stagingStatus: status));

        Assert.Equal(note, Assert.Single((await Service().PrintPickingTicketsAsync(new(Warehouse))).Value).StagingNote);
    }

    [Fact]
    public async Task Picking_lines_show_ownership_condition_and_serial_indicator()
    {
        _db.PickingTickets.Add(Ticket());
        _db.Products.AddRange([
            Product(product: "P1", clientOwned: "N", type: "GS", serial: "N"),
            Product(product: "P2", clientOwned: "Y", client: 5, contract: "C1", type: "BR", serial: "Y"),
            Product(ticket: 999, product: "P3")]);

        var lines = Assert.Single((await Service().PrintPickingTicketsAsync(new(Warehouse))).Value).Lines;

        Assert.Equal(2, lines.Count);
        Assert.Equal(("Acuative", "Good", "No", 15), (lines[0].Ownership, lines[0].Condition, lines[0].SerialIndicator, lines[0].QuantityOnHand));
        Assert.Equal(("5  C1", "Bad", "Yes"), (lines[1].Ownership, lines[1].Condition, lines[1].SerialIndicator));
    }

    [Theory]
    [InlineData("GS", "Good")]
    [InlineData("GN", "Good")]
    [InlineData("GR", "Good")]
    [InlineData("BS", "Bad")]
    public async Task Picking_condition_is_good_for_the_good_type_indicators(string type, string condition)
    {
        _db.PickingTickets.Add(Ticket());
        _db.Products.Add(Product(type: type));

        Assert.Equal(condition, Assert.Single(Assert.Single((await Service().PrintPickingTicketsAsync(new(Warehouse))).Value).Lines).Condition);
    }

    [Fact]
    public async Task Picking_serials_list_the_assigned_serials_then_blank_lines_up_to_the_quantity()
    {
        _db.PickingTickets.Add(Ticket());
        _db.Products.Add(Product(quantity: 3, serial: "Y"));
        _db.Serials.AddRange([
            new PickingSerialRow(100, "P1", 7, "GS", "N", "SN-A"),
            new PickingSerialRow(100, "P1", 7, "GN", "N", "OTHER TYPE"),
            new PickingSerialRow(101, "P1", 7, "GS", "N", "OTHER TICKET")]);

        var line = Assert.Single(Assert.Single((await Service().PrintPickingTicketsAsync(new(Warehouse))).Value).Lines);

        Assert.Equal("Assign SN: SN-A\nSN:____________________\nSN:____________________\n", line.Serials);
    }

    [Fact]
    public async Task Picking_serials_are_blank_for_a_product_without_serials()
    {
        _db.PickingTickets.Add(Ticket());
        _db.Products.Add(Product(serial: "N"));

        Assert.Null(Assert.Single(Assert.Single((await Service().PrintPickingTicketsAsync(new(Warehouse))).Value).Lines).Serials);
    }

    [Fact]
    public async Task Picking_comments_list_each_comment_of_the_product_with_its_date()
    {
        _db.PickingTickets.Add(Ticket());
        _db.Products.Add(Product());
        _db.Comments.AddRange([
            new PickingCommentRow("P1", 7, "Top shelf", new DateTime(2026, 3, 1, 14, 5, 9)),
            new PickingCommentRow("P1", 8, "Other manufacturer", new DateTime(2026, 3, 1)),
            new PickingCommentRow("P1", 7, "Fragile", new DateTime(2026, 3, 2, 8, 0, 0))]);

        var line = Assert.Single(Assert.Single((await Service().PrintPickingTicketsAsync(new(Warehouse))).Value).Lines);

        Assert.Equal("3/1/2026 2:05:09 PM : Top shelf\n3/2/2026 8:00:00 AM : Fragile\n", line.Comments);
    }

    [Fact]
    public async Task Picking_location_lists_the_bins_of_the_product_and_owner()
    {
        _db.PickingTickets.Add(Ticket());
        _db.Products.AddRange([Product(product: "P1"), Product(product: "P2", clientOwned: "Y", client: 5, contract: "C1")]);
        _db.Bins.AddRange([
            new BinLocationRow("P1", 7, 0, "0", "A", 1, "B"),
            new BinLocationRow("P1", 7, 0, "0", "C", 12, "D"),
            new BinLocationRow("P1", 7, 5, "C1", "X", 9, "X"),
            new BinLocationRow("P2", 7, 5, "C1", "E", 3, "F"),
            new BinLocationRow("P2", 8, 5, "C1", "Z", 9, "Z")]);

        var lines = Assert.Single((await Service().PrintPickingTicketsAsync(new(Warehouse))).Value).Lines;

        Assert.Equal("Location:  A1B C12D", lines[0].Location);
        Assert.Equal("Location:  E3F", lines[1].Location);
    }

    [Fact]
    public async Task Picking_location_is_blank_when_staging_is_complete()
    {
        _db.PickingTickets.Add(Ticket(staging: "Y", stagingStatus: "S"));
        _db.Products.Add(Product());
        _db.Bins.Add(new BinLocationRow("P1", 7, 0, "0", "A", 1, "B"));

        Assert.Null(Assert.Single(Assert.Single((await Service().PrintPickingTicketsAsync(new(Warehouse))).Value).Lines).Location);
    }

    // ---- Reprint ----

    [Fact]
    public async Task Reprint_reads_one_ticket_with_its_status_and_changes_nothing()
    {
        _db.PickingTickets.Add(Ticket(status: "P"));
        _db.Products.Add(Product());

        var ticket = Assert.Single((await Service().ReprintAsync(Warehouse, 100)).Value);

        Assert.Equal(100, ticket.TicketNumber);
        Assert.Equal([$"picking {Warehouse} 100 O", $"products {Warehouse} 100 P", $"bins {Warehouse} P1"], _db.Calls);
        Assert.Empty(_db.Picks);
    }

    [Fact]
    public async Task Reprint_of_an_unknown_ticket_returns_nothing()
    {
        Assert.Empty((await Service().ReprintAsync(Warehouse, 404)).Value);
        Assert.Equal([$"picking {Warehouse} 404 O"], _db.Calls);
    }

    // ---- 5:00 PM report ----

    [Fact]
    public async Task After_5pm_with_no_ticket_reads_no_products()
    {
        Assert.Empty((await Service().GetAfter5PmReportAsync(Warehouse)).Value);
        Assert.Equal([$"after5pm {Warehouse}"], _db.Calls);
    }

    [Fact]
    public async Task After_5pm_lists_the_tickets_with_their_products()
    {
        _db.After5PmTickets.AddRange([
            new After5PmTicketRow(100, 9100, new DateTime(2026, 3, 10), "S", "Released", 5, "C1", "ACME", "Jane Doe", "FEDEX", "Note", "C"),
            new After5PmTicketRow(101, 9101, null, null, "Picked", 77, null, "VENDOR CO", null, null, null, "V"),
            new After5PmTicketRow(102, 9102, null, "O", "Picked", 88, null, "TECH", null, "UPS", null, "T")]);
        _db.After5PmProducts.AddRange([
            new After5PmProductRow(100, "P1", "HP", "Router", 2),
            new After5PmProductRow(101, "P2", "CISCO", "Switch", 1),
            new After5PmProductRow(100, "P3", "HP", "Cable", 5)]);

        var tickets = (await Service().GetAfter5PmReportAsync(Warehouse)).Value;

        Assert.Equal([$"after5pm {Warehouse}", "after5pm products 100,101,102"], _db.Calls);
        Assert.Equal(("Client/Contract", "5 - C1 : ACME", "Ship Via: FEDEX", true), (tickets[0].CustomerCaption, tickets[0].Customer, tickets[0].ShipVia, tickets[0].InStaging));
        Assert.Equal(["P1", "P3"], tickets[0].Products.Select(p => p.ProductId));
        Assert.Equal(("VendorId VendorName", "77 -  : VENDOR CO", "Ship Via: ", false), (tickets[1].CustomerCaption, tickets[1].Customer, tickets[1].ShipVia, tickets[1].InStaging));
        Assert.Equal("TechId TechName", tickets[2].CustomerCaption);
        Assert.Empty(tickets[2].Products);
    }
}
