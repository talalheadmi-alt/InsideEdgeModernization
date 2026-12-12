using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.ScrollingReports;
using Acuative.InsideEdge.Application.ScrollingReports.Contracts;
using Acuative.InsideEdge.Application.ScrollingReports.Persistence;
using Acuative.InsideEdge.Application.ScrollingReports.Services;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Results;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.UnitTests.Application.ScrollingReports;

/// <summary>
/// Legacy ScrollingReport\CriticalShipments, OpenStagingTickets and PendingCabinetAssemblies with their ScrollingReports
/// and ScrollingRpt base classes: the warehouse list, the refresh interval (1 to 6 minutes, 0 to 3600 seconds for
/// Pending Cabinet Assemblies), the refresh operation that lets a user stop the refresh, the required warehouse
/// (message 234) and the grid rules. Today is Tuesday 10 March 2026.
/// </summary>
public sealed class ScrollingReportServiceTests
{
    private const int User = 501;
    private static readonly DateTime Now = new(2026, 3, 10, 9, 30, 0);

    private readonly FakeWarehouseQueries _warehouses = new();
    private readonly FakeOperationPermissions _permissions = new();
    private readonly ScrollingReportOptions _options = new();
    private readonly FakeCriticalShipmentQueries _critical = new();
    private readonly FakeOpenStagingTicketQueries _staging = new();
    private readonly FakePendingCabinetAssemblyQueries _cabinets = new();

    public ScrollingReportServiceTests() =>
        _warehouses.ParentWarehouses.Add(new ParentWarehouseOption(6668, "DALLAS", "1 Main", "Dallas", "TX", "75001"));

    private FixedTimeProvider Clock => new(new DateTimeOffset(Now, TimeSpan.Zero));

    private CriticalShipmentService Critical(int? user = User) =>
        new(_critical, _warehouses, _permissions, new FakeCurrentUser(user), Options.Create(_options), Clock);

    private OpenStagingTicketService Staging() =>
        new(_staging, _warehouses, _permissions, new FakeCurrentUser(User), Options.Create(_options), Clock);

    private PendingCabinetAssemblyService Cabinets() =>
        new(_cabinets, _warehouses, _permissions, new FakeCurrentUser(User), Options.Create(_options), Clock);

    private static string[] WarehouseErrors<T>(Result<T> result)
    {
        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        return result.Error.ValidationErrors!["warehouseId"];
    }

    // ---- Options ----

    [Fact]
    public async Task Options_list_the_parent_warehouses_and_the_configured_interval()
    {
        _options.CriticalShipmentsRefreshSeconds = 120;

        var options = await Critical().GetOptionsAsync();

        Assert.Equal(120, options.RefreshSeconds);
        Assert.Equal("DALLAS", Assert.Single(options.Warehouses).WhseDesc);
    }

    [Theory]
    [InlineData(59, 60)]
    [InlineData(60, 60)]
    [InlineData(360, 360)]
    [InlineData(361, 60)]
    [InlineData(0, 60)]
    public async Task An_interval_outside_one_to_six_minutes_refreshes_every_minute(int configured, int expected)
    {
        _options.OpenStagingTicketsRefreshSeconds = configured;

        Assert.Equal(expected, (await Staging().GetOptionsAsync()).RefreshSeconds);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(30, 30)]
    [InlineData(3600, 3600)]
    [InlineData(3601, 0)]
    [InlineData(-1, 0)]
    public async Task Pending_cabinet_assemblies_refresh_every_0_to_3600_seconds(int configured, int expected)
    {
        _options.PendingCabinetAssembliesRefreshSeconds = configured;

        Assert.Equal(expected, (await Cabinets().GetOptionsAsync()).RefreshSeconds);
    }

    [Theory]
    [InlineData(PermissionLevel.Update, true)]
    [InlineData(PermissionLevel.View, false)]
    [InlineData(PermissionLevel.None, false)]
    public async Task Only_update_on_the_refresh_operation_lets_the_user_stop_the_refresh(PermissionLevel level, bool canStop)
    {
        _permissions.Operations[(LegacyMenus.CriticalShipments, LegacyMenus.CriticalShipmentsRefreshOperation)] = level;

        Assert.Equal(canStop, (await Critical().GetOptionsAsync()).CanStopRefresh);
        Assert.Equal([User], _permissions.EmployeesAsked);
    }

    [Fact]
    public async Task Without_a_user_the_refresh_cannot_be_stopped()
    {
        _permissions.Operations[(LegacyMenus.CriticalShipments, LegacyMenus.CriticalShipmentsRefreshOperation)] = PermissionLevel.Update;

        Assert.False((await Critical(user: null).GetOptionsAsync()).CanStopRefresh);
        Assert.Empty(_permissions.EmployeesAsked);
    }

    [Fact]
    public async Task Each_screen_asks_its_own_refresh_operation()
    {
        _permissions.Operations[(LegacyMenus.OpenStagingTickets, LegacyMenus.OpenStagingTicketsRefreshOperation)] = PermissionLevel.Update;
        _permissions.Operations[(LegacyMenus.PendingCabinetAssemblies, LegacyMenus.PendingCabinetAssembliesRefreshOperation)] = PermissionLevel.Update;

        Assert.True((await Staging().GetOptionsAsync()).CanStopRefresh);
        Assert.True((await Cabinets().GetOptionsAsync()).CanStopRefresh);
        Assert.False((await Critical().GetOptionsAsync()).CanStopRefresh);
    }

    // ---- Warehouse required (message 234) ----

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Every_retrieve_needs_a_warehouse(int? warehouse)
    {
        Assert.Equal(["Please select Warehouse."], WarehouseErrors(await Critical().GetAsync(warehouse)));
        Assert.Equal(["Please select Warehouse."], WarehouseErrors(await Staging().GetAsync(warehouse)));
        Assert.Equal(["Please select Warehouse."], WarehouseErrors(await Cabinets().SearchAsync(new(warehouse, 5, "C1"))));
        Assert.Empty(_critical.Warehouses);
        Assert.Empty(_staging.Warehouses);
        Assert.Empty(_cabinets.Searches);
    }

    // ---- Critical Shipments ----

    private static CriticalShipmentRow Shipment(int ticket, string? staging = "N", string? escalation = null, string? hold = "N", int? daysLate = null) =>
        new(ticket, 9000 + ticket, "Client", "Released", staging, "SHIP TO", "Dallas, TX", "FEDEX", Now.AddDays(-3), Now.Date, Now.Date, daysLate, escalation, hold);

    [Fact]
    public async Task Critical_shipments_lists_today_and_late_in_procedure_order()
    {
        _critical.Today.AddRange([Shipment(2), Shipment(1)]);
        _critical.Late.Add(Shipment(3, daysLate: 4));

        var result = (await Critical().GetAsync(6668)).Value;

        Assert.Equal([2, 1], result.Today.Select(r => r.TicketNumber));
        Assert.Equal(4, Assert.Single(result.Late).DaysLate);
        Assert.Equal(Now, result.RetrievedAt);
        Assert.Equal([6668, 6668], _critical.Warehouses);
    }

    [Theory]
    [InlineData("Y", "Yes")]
    [InlineData("N", "No")]
    [InlineData(null, "No")]
    public async Task Critical_stage_is_yes_for_a_staged_ticket(string? indicator, string expected)
    {
        _critical.Today.Add(Shipment(1, staging: indicator));

        Assert.Equal(expected, Assert.Single((await Critical().GetAsync(6668)).Value.Today).Stage);
    }

    [Theory]
    [InlineData("E", "N", true)]
    [InlineData("E", null, true)]
    [InlineData("E", "Y", false)]
    [InlineData(null, "N", false)]
    public async Task Critical_an_escalated_ticket_not_on_hold_is_highlighted(string? escalation, string? hold, bool escalated)
    {
        _critical.Late.Add(Shipment(1, escalation: escalation, hold: hold));

        Assert.Equal(escalated, Assert.Single((await Critical().GetAsync(6668)).Value.Late).Escalated);
    }

    // ---- Open Staging Tickets ----

    private static OpenStagingTicketRow Staged(int? productTicket = 700, string? due = "03/12/2026", string? hold = "N", string? escalation = null) =>
        new(9001, productTicket, due, hold, "Released", "03/09/2026", 800, "DAL", "Staging", "5: C1", "SITE", "Dallas, TX, USA", "SMITH", "03/11/2026", escalation);

    [Fact]
    public async Task Open_staging_maps_the_procedure_columns()
    {
        _staging.Rows.Add(Staged());

        var row = Assert.Single((await Staging().GetAsync(6668)).Value.Rows);

        Assert.Equal(700, row.ProductTicketNumber);
        Assert.Equal(new DateTime(2026, 3, 12), row.ProductDueDate);
        Assert.Equal(new DateTime(2026, 3, 9), row.TestRoomDate);
        Assert.Equal(new DateTime(2026, 3, 11), row.ScheduledDate);
        Assert.Equal((800, "DAL", "Staging", "SMITH"), (row.LaborTicketNumber, row.Office, row.Service, row.ScheduledTo));
        Assert.False(row.Overdue);
        Assert.False(row.Escalated);
        Assert.Equal([6668], _staging.Warehouses);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(null)]
    public async Task Open_staging_shows_no_product_ticket_for_0(int? ticket)
    {
        _staging.Rows.Add(Staged(productTicket: ticket));

        Assert.Null(Assert.Single((await Staging().GetAsync(6668)).Value.Rows).ProductTicketNumber);
    }

    [Theory]
    [InlineData("Y", "Y")]
    [InlineData("N", "N")]
    [InlineData("X", "N")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public async Task Open_staging_hold_is_Y_N_or_blank(string? indicator, string expected)
    {
        _staging.Rows.Add(Staged(hold: indicator));

        Assert.Equal(expected, Assert.Single((await Staging().GetAsync(6668)).Value.Rows).Hold);
    }

    [Theory]
    [InlineData("03/09/2026", true)]
    [InlineData("03/10/2026", true)]
    [InlineData("03/11/2026", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public async Task Open_staging_a_product_due_today_or_earlier_is_overdue(string? due, bool overdue)
    {
        _staging.Rows.Add(Staged(due: due));

        Assert.Equal(overdue, Assert.Single((await Staging().GetAsync(6668)).Value.Rows).Overdue);
    }

    [Fact]
    public async Task Open_staging_an_escalated_product_ticket_is_red()
    {
        _staging.Rows.Add(Staged(escalation: "E"));

        Assert.True(Assert.Single((await Staging().GetAsync(6668)).Value.Rows).Escalated);
    }

    // ---- Pending Cabinet Assemblies ----

    [Theory]
    [InlineData(null, "C1", 0, "")]
    [InlineData(0, "C1", 0, "")]
    [InlineData(5, null, 5, "")]
    [InlineData(5, " C1 ", 5, "C1")]
    public async Task Cabinets_search_all_clients_unless_one_is_given_and_a_contract_only_with_a_client(int? client, string? contract, int expectedClient, string expectedContract)
    {
        var rows = (await Cabinets().SearchAsync(new(6668, client, contract))).Value;

        Assert.Equal((6668, expectedClient, expectedContract), Assert.Single(_cabinets.Searches));
        Assert.Equal(Now, rows.RetrievedAt);
    }

    [Fact]
    public async Task Cabinets_return_the_rows_in_query_order()
    {
        _cabinets.Rows.Add(new PendingCabinetAssemblyDto("CAB1", "Cabinet", "SN1", Now, "NO", null, 1, 2, "5: C1 - Contract", "SITE", "Dallas, TX, USA"));
        _cabinets.Rows.Add(new PendingCabinetAssemblyDto("CAB2", "Cabinet", null, null, "YES", "YES", 3, 4, null, "SITE", null));

        Assert.Equal(["CAB1", "CAB2"], (await Cabinets().SearchAsync(new(6668, null, null))).Value.Rows.Select(r => r.MaterialId));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-3)]
    public async Task Cabinets_list_no_contracts_without_a_client(int? client)
    {
        Assert.Empty(await Cabinets().GetContractsAsync(client));
        Assert.Empty(_cabinets.ContractClients);
    }

    [Fact]
    public async Task Cabinets_list_the_contracts_of_the_client()
    {
        _cabinets.Contracts.Add(new CabinetContractOption("C1", "Contract one", 5, "ACME"));

        Assert.Equal("C1", Assert.Single(await Cabinets().GetContractsAsync(5)).ContractCode);
        Assert.Equal([5], _cabinets.ContractClients);
    }

    [Theory]
    [InlineData("N", "TLS")]
    [InlineData("Y", "Client")]
    [InlineData(null, "Client")]
    public async Task Cabinet_products_show_TLS_for_an_Acuative_product(string? clientOwned, string owner)
    {
        _cabinets.Products.Add(new CabinetProductRow("CAB1", "HP", clientOwned, "New", 2, "SN1\r\nSN2"));

        var product = Assert.Single(await Cabinets().GetProductsAsync(42));

        Assert.Equal(owner, product.Owner);
        Assert.Equal(("CAB1", "HP", "New", 2, "SN1\r\nSN2"), (product.ProductId, product.Manufacturer, product.ProductType, product.Ordered, product.Serials));
        Assert.Equal([42], _cabinets.ProductTickets);
    }
}
