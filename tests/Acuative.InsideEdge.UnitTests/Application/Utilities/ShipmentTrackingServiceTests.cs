using Acuative.InsideEdge.Application.Interfaces.Integrations;
using Acuative.InsideEdge.Application.Utilities;
using Acuative.InsideEdge.Application.Utilities.Contracts;
using Acuative.InsideEdge.Application.Utilities.Services;
using Acuative.InsideEdge.SharedKernel.Results;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using static Acuative.InsideEdge.UnitTests.Application.Utilities.FakeTrackingDb;

namespace Acuative.InsideEdge.UnitTests.Application.Utilities;

/// <summary>
/// Legacy Acuative.Shipment.TrackService ShipmentTracking.xaml.cs: Retrieve (from date required, to date not before it,
/// FedEx or UPS, a ticket number lists any carrier), Update Tracking (only the selected rows with is_track YES, each
/// reply saved, a failed carrier call shown as PROGRAM_ERROR) and the automatic "Auto" / "Auto UPS" runs.
/// Today is Tuesday 10 March 2026.
/// </summary>
public sealed class ShipmentTrackingServiceTests
{
    private static readonly DateTime Today = new(2026, 3, 10);
    private static readonly DateTime From = new(2026, 3, 1);

    private readonly FakeTrackingDb _db = new();
    private readonly FakeTracker _fedEx = new(Carriers.FedEx);
    private readonly FakeTracker _ups = new(Carriers.Ups);
    private readonly ShipmentTrackingOptions _options = new() { UserId = 11005, AutomaticDays = 30, MaxParallelRequests = 3 };

    private ShipmentTrackingService Service(FakeTracker? fedEx = null, FakeTracker? ups = null) =>
        new(_db, _db, fedEx ?? _fedEx, ups ?? _ups, Options.Create(_options),
            new FixedTimeProvider(new DateTimeOffset(Today.AddHours(9), TimeSpan.Zero)), NullLogger<ShipmentTrackingService>.Instance);

    private static ShipmentTrackingSearch Search(string? carrier = "FED", DateTime? from = null, DateTime? to = null, int? ticket = null, int? client = null, string? contract = null) =>
        new(carrier, from ?? From, to, ticket, client, contract);

    private static IReadOnlyDictionary<string, string[]> Errors<T>(Result<T> result)
    {
        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        return result.Error.ValidationErrors!;
    }

    // ---- Retrieve ----

    [Fact]
    public async Task Retrieve_needs_a_from_date()
    {
        Assert.Equal(["Select from date."], Errors(await Service().SearchAsync(new(null, null, null, null, null, null)))["fromDate"]);
        Assert.Empty(_db.Searches);
    }

    [Fact]
    public async Task Retrieve_refuses_a_to_date_before_the_from_date()
    {
        Assert.Equal(["To date should be greater than from date."], Errors(await Service().SearchAsync(Search(to: From.AddDays(-1))))["toDate"]);
    }

    [Fact]
    public async Task Retrieve_accepts_one_day()
    {
        Assert.True((await Service().SearchAsync(Search(from: From.AddHours(8), to: From))).IsSuccess);
        Assert.Equal((From, From), (_db.Searches[0].From, _db.Searches[0].To));
    }

    [Theory]
    [InlineData("FED", "FED")]
    [InlineData("ups", "UPS")]
    [InlineData(" UPS ", "UPS")]
    [InlineData(null, "FED")]
    [InlineData("DHL", "FED")]
    public async Task Retrieve_lists_FedEx_unless_UPS_is_chosen(string? carrier, string expected)
    {
        await Service().SearchAsync(Search(carrier));

        Assert.Equal(expected, _db.Searches[0].Carrier);
    }

    [Fact]
    public async Task Retrieve_by_ticket_lists_any_carrier()
    {
        await Service().SearchAsync(Search("UPS", ticket: 777));

        Assert.Equal((string.Empty, 777), (_db.Searches[0].Carrier, _db.Searches[0].Ticket));
    }

    [Fact]
    public async Task Retrieve_passes_the_legacy_defaults_for_blank_filters()
    {
        await Service().SearchAsync(Search(ticket: 0, client: -1, contract: " "));

        var search = _db.Searches[0];
        Assert.Equal(("FED", From, Today, 0, 0, "0", false), search);
    }

    [Fact]
    public async Task Retrieve_passes_the_client_and_trimmed_contract()
    {
        await Service().SearchAsync(Search(to: Today.AddDays(-1), client: 15, contract: " ABC "));

        Assert.Equal((15, "ABC", Today.AddDays(-1)), (_db.Searches[0].Client, _db.Searches[0].Contract, _db.Searches[0].To));
    }

    // ---- Update Tracking ----

    [Fact]
    public async Task Update_checks_the_filters_and_needs_a_selection()
    {
        var errors = Errors(await Service().UpdateTrackingAsync(new UpdateTrackingRequest(new(null, null, null, null, null, null), [new(0, "X"), new(5, " ")])));

        Assert.True(errors.ContainsKey("fromDate"));
        Assert.Equal(["Please Select Tracking Numbers. Delivered and Error Status will not be tracked."], errors[ShipmentTrackingService.SelectedField]);
        Assert.Empty(_db.Searches);
    }

    [Fact]
    public async Task Delivered_and_error_rows_are_not_tracked_even_when_selected()
    {
        _db.Rows.AddRange([Row(1, "111", trackIt: "NO"), Row(2, "222", trackIt: "NO")]);

        var errors = Errors(await Service().UpdateTrackingAsync(new(Search(), [new(1, "111"), new(2, "222")])));

        Assert.Equal(["Please Select Tracking Numbers. Delivered and Error Status will not be tracked."], errors[ShipmentTrackingService.SelectedField]);
        Assert.Empty(_fedEx.Calls);
    }

    [Fact]
    public async Task Only_the_selected_trackable_rows_are_tracked_and_saved()
    {
        _db.Rows.AddRange([Row(1, "111"), Row(2, "222"), Row(3, "333", trackIt: "NO"), Row(4, "444")]);

        var result = await Service().UpdateTrackingAsync(new(Search(), [new(1, " 111 "), new(3, "333"), new(4, "444"), new(9, "999")]));

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value.Tracked);
        Assert.Empty(result.Value.Failures);
        Assert.Equal(["111", "444"], _fedEx.Calls.Select(c => c.Number).Order());
        Assert.Equal([(1, "111"), (4, "444")], _db.Saved.Select(s => (s.Ticket, s.TrackingNumber)));
        Assert.All(_db.Saved, s => Assert.Equal(("FED", 11005), (s.Carrier, s.User)));
    }

    [Fact]
    public async Task The_ticket_number_goes_to_the_carrier_as_the_reference()
    {
        _db.Rows.Add(Row(42, "111"));

        await Service().UpdateTrackingAsync(new(Search(), [new(42, "111")]));

        Assert.Equal(("111", "42"), Assert.Single(_fedEx.Calls));
    }

    [Fact]
    public async Task Each_row_is_tracked_with_its_own_carrier()
    {
        _db.Rows.AddRange([Row(1, "111", carrier: "FED"), Row(2, "1Z2", carrier: "UPS"), Row(3, "333", carrier: null)]);

        var result = await Service().UpdateTrackingAsync(new(Search("UPS", ticket: 1), [new(1, "111"), new(2, "1Z2"), new(3, "333")]));

        Assert.Equal(3, result.Value.Tracked);
        Assert.Equal(["111"], _fedEx.Calls.Select(c => c.Number));
        Assert.Equal(["1Z2", "333"], _ups.Calls.Select(c => c.Number).Order());
        Assert.Equal([("FED", 1), ("UPS", 2), ("UPS", 3)], _db.Saved.Select(s => (s.Carrier, s.Ticket)));
    }

    [Fact]
    public async Task The_carrier_reply_is_saved_as_returned()
    {
        _db.Rows.Add(Row(1, "111"));
        var reply = TrackingResult.Failed("111", Carriers.FedEx, "ERROR", "Tracking number cannot be found.");
        _fedEx.Replies["111"] = reply;

        var result = await Service().UpdateTrackingAsync(new(Search(), [new(1, "111")]));

        Assert.Equal(1, result.Value.Tracked);
        Assert.Same(reply, Assert.Single(_db.Saved).Result);
    }

    [Fact]
    public async Task An_unconfigured_carrier_is_unavailable_and_nothing_is_tracked()
    {
        _db.Rows.AddRange([Row(1, "111"), Row(2, "1Z2", carrier: "UPS")]);

        var result = await Service(ups: new FakeTracker(Carriers.Ups, configured: false))
            .UpdateTrackingAsync(new(Search(), [new(1, "111"), new(2, "1Z2")]));

        Assert.Equal(ErrorType.Unavailable, result.Error.Type);
        Assert.Equal("Carrier tracking is not configured on this server.", result.Error.Message);
        Assert.Empty(_fedEx.Calls);
        Assert.Empty(_db.Saved);
    }

    [Fact]
    public async Task A_failed_carrier_call_is_reported_and_the_other_rows_are_still_saved()
    {
        _db.Rows.AddRange([Row(1, "111"), Row(2, "222"), Row(3, "333")]);
        _fedEx.Unreachable.Add("222");

        var result = await Service().UpdateTrackingAsync(new(Search(), [new(1, "111"), new(2, "222"), new(3, "333")]));

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value.Tracked);
        var failure = Assert.Single(result.Value.Failures);
        Assert.Equal(new TrackingFailureDto(2, "222", "PROGRAM_ERROR", "FedEx tracking did not answer. Try again later."), failure);
        Assert.Equal([1, 3], _db.Saved.Select(s => s.Ticket));
    }

    [Fact]
    public async Task A_save_the_procedure_refuses_is_reported()
    {
        _db.Rows.AddRange([Row(1, "111"), Row(2, "222")]);
        _db.SaveErrors["111"] = " Duplicate shipment ";

        var result = await Service().UpdateTrackingAsync(new(Search(), [new(1, "111"), new(2, "222")]));

        Assert.Equal(1, result.Value.Tracked);
        Assert.Equal(new TrackingFailureDto(1, "111", "PROGRAM_ERROR", "Duplicate shipment"), Assert.Single(result.Value.Failures));
    }

    [Fact]
    public async Task Update_returns_the_grid_reloaded_after_the_saves()
    {
        _db.Rows.Add(Row(1, "111"));

        var result = await Service().UpdateTrackingAsync(new(Search(), [new(1, "111")]));

        Assert.Equal(2, _db.Searches.Count);
        Assert.All(_db.Searches, s => Assert.False(s.Automatic));
        Assert.Single(result.Value.Rows);
    }

    [Fact]
    public async Task Many_rows_are_all_tracked_with_bounded_parallel_calls()
    {
        for (var ticket = 1; ticket <= 25; ticket++)
        {
            _db.Rows.Add(Row(ticket, "T" + ticket));
        }

        var result = await Service().UpdateTrackingAsync(new(Search(), _db.Rows.Select(r => new TrackingKey(r.TicketNumber, r.TrackingNumber)).ToList()));

        Assert.Equal(25, result.Value.Tracked);
        Assert.Equal(Enumerable.Range(1, 25), _db.Saved.Select(s => s.Ticket));
    }

    // ---- Automatic mode ----

    [Fact]
    public async Task The_automatic_run_skips_an_unconfigured_carrier()
    {
        var summary = await Service(fedEx: new FakeTracker(Carriers.FedEx, configured: false)).RunAutomaticAsync("FED");

        Assert.Equal(new AutomaticTrackingSummary("FED", 0, 0, 0), summary);
        Assert.Empty(_db.Searches);
    }

    [Theory]
    [InlineData("FED", "FED")]
    [InlineData("ups", "UPS")]
    public async Task The_automatic_run_tracks_the_trackable_airbills_of_the_last_days(string carrier, string expected)
    {
        _db.Rows.AddRange([Row(1, "111"), Row(2, "222", trackIt: "NO"), Row(3, "333")]);
        _ups.Unreachable.Add("333");

        var summary = await Service().RunAutomaticAsync(carrier);

        Assert.Equal((expected, Today.AddDays(-30), Today, 0, 0, "0", true), Assert.Single(_db.Searches));
        Assert.Equal(expected == "UPS" ? new AutomaticTrackingSummary("UPS", 2, 1, 1) : new AutomaticTrackingSummary("FED", 2, 2, 0), summary);
        Assert.All(_db.Saved, s => Assert.Equal((expected, 11005), (s.Carrier, s.User)));
    }
}
