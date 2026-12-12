using System.Collections.Concurrent;
using System.Globalization;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Interfaces.Integrations;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Utilities;
using Acuative.InsideEdge.Application.Utilities.Contracts;
using Acuative.InsideEdge.SharedKernel.Results;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.Application.Utilities.Services;

/// <summary>
/// Shipment Tracking (legacy menu "ShipmentTracking", which started the WPF program Acuative.Shipment.TrackService).
/// Retrieve lists the shipped product tickets of a carrier (FED or UPS) between two ship dates through
/// usp_track_get_ticket_airbills; a ticket number lists that ticket whatever the carrier.
/// Update Tracking asks the carrier about each selected row that is still trackable (not delivered, no error, shipped
/// before today), saves each reply with usp_track_insert / usp_track_insert_ups and reloads the grid. A row whose carrier
/// call fails is reported back (legacy status PROGRAM_ERROR) and not saved. The automatic mode (legacy "Auto" and
/// "Auto UPS") does the same for every trackable airbill of the carrier shipped in the last <see cref="ShipmentTrackingOptions.AutomaticDays"/> days.
/// </summary>
public sealed class ShipmentTrackingService(
    IShipmentTrackingQueries queries,
    IShipmentTrackingStore store,
    [FromKeyedServices(Carriers.FedEx)] IShipmentTracker fedEx,
    [FromKeyedServices(Carriers.Ups)] IShipmentTracker ups,
    IOptions<ShipmentTrackingOptions> options,
    TimeProvider timeProvider,
    ILogger<ShipmentTrackingService> logger) : IShipmentTrackingService
{
    public const string FedEx = "FED";
    public const string Ups = "UPS";

    /// <summary>Legacy is_track value of a row that can be tracked.</summary>
    public const string Trackable = "YES";

    /// <summary>Legacy exception code of a row whose carrier call failed.</summary>
    public const string ProgramError = "PROGRAM_ERROR";

    public const string SelectedField = "selected";

    public async Task<Result<IReadOnlyList<ShipmentTrackingRowDto>>> SearchAsync(ShipmentTrackingSearch search, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(search);
        var errors = new FieldErrors();
        Validate(search, errors);
        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        return Result<IReadOnlyList<ShipmentTrackingRowDto>>.Success(await LoadAsync(search, ct));
    }

    public async Task<Result<UpdateTrackingResult>> UpdateTrackingAsync(UpdateTrackingRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var search = request.Search ?? new ShipmentTrackingSearch(null, null, null, null, null, null);
        var errors = new FieldErrors();
        Validate(search, errors);
        var selected = (request.Selected ?? [])
            .Where(k => k is not null && k.TicketNumber > 0 && !string.IsNullOrWhiteSpace(k.TrackingNumber))
            .Select(k => (k.TicketNumber, TrackingNumber: k.TrackingNumber!.Trim()))
            .ToHashSet();
        if (selected.Count == 0)
        {
            errors.Add(SelectedField, ErrorMessages.UtilityTrackingNoneSelected);
        }

        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        // Legacy: list.FindAll(selected && is_track == "YES") on the rows of the last Retrieve.
        var rows = (await LoadAsync(search, ct))
            .Where(r => IsTrackable(r) && selected.Contains((r.TicketNumber, r.TrackingNumber!.Trim())))
            .Select(r => (Carrier: CarrierOf(r, search.Carrier), Row: r))
            .ToList();
        if (rows.Count == 0)
        {
            var none = new FieldErrors();
            none.Add(SelectedField, ErrorMessages.UtilityTrackingNoneSelected);
            return none.ToError()!;
        }

        if (rows.Select(r => r.Carrier).Distinct().FirstOrDefault(c => !TrackerOf(c).IsConfigured) is { } missing)
        {
            return Error.Unavailable("tracking.not_configured", ErrorMessages.UtilityTrackingNotConfigured);
        }

        var (tracked, failures) = await TrackAsync(rows, ct);
        return new UpdateTrackingResult(await LoadAsync(search, ct), tracked, failures);
    }

    public async Task<AutomaticTrackingSummary> RunAutomaticAsync(string carrier, CancellationToken ct = default)
    {
        var code = CarrierCode(carrier);
        if (!TrackerOf(code).IsConfigured)
        {
            logger.LogInformation("Automatic shipment tracking skipped: {Carrier} tracking is not configured.", code);
            return new AutomaticTrackingSummary(code, 0, 0, 0);
        }

        var today = timeProvider.GetLocalNow().Date;
        var rows = (await queries.SearchAsync(code, today.AddDays(-Math.Max(0, options.Value.AutomaticDays)), today, 0, 0, "0", automatic: true, ct))
            .Where(IsTrackable)
            .Select(r => (Carrier: code, Row: r))
            .ToList();
        var (tracked, failures) = await TrackAsync(rows, ct);
        logger.LogInformation(
            "Automatic shipment tracking for {Carrier}: {Found} airbills, {Tracked} tracked, {Failed} failed.", code, rows.Count, tracked, failures.Count);
        return new AutomaticTrackingSummary(code, rows.Count, tracked, failures.Count);
    }

    /// <summary>Legacy UpdateGrid checks: a from date, and a to date not before it.</summary>
    private static void Validate(ShipmentTrackingSearch search, FieldErrors errors)
    {
        if (search.FromDate is null)
        {
            errors.Add("fromDate", ErrorMessages.UtilityTrackingFromDateRequired);
        }
        else if (search.ToDate is { } to && to.Date < search.FromDate.Value.Date)
        {
            errors.Add("toDate", ErrorMessages.UtilityTrackingInvalidRange);
        }
    }

    private async Task<IReadOnlyList<ShipmentTrackingRowDto>> LoadAsync(ShipmentTrackingSearch search, CancellationToken ct)
    {
        var ticket = search.TicketNumber is > 0 ? search.TicketNumber.Value : 0;
        var carrier = ticket > 0 ? string.Empty : CarrierCode(search.Carrier);
        var contract = string.IsNullOrWhiteSpace(search.ContractCode) ? "0" : search.ContractCode.Trim();
        return await queries.SearchAsync(
            carrier,
            search.FromDate!.Value.Date,
            (search.ToDate ?? timeProvider.GetLocalNow().Date).Date,
            ticket,
            search.ClientId is > 0 ? search.ClientId.Value : 0,
            contract,
            automatic: false,
            ct);
    }

    /// <summary>Calls the carriers (a few at a time), then saves the replies one by one.</summary>
    private async Task<(int Tracked, IReadOnlyList<TrackingFailureDto> Failures)> TrackAsync(
        IReadOnlyList<(string Carrier, ShipmentTrackingRowDto Row)> rows, CancellationToken ct)
    {
        var replies = new ConcurrentDictionary<int, TrackingResult>();
        var failures = new ConcurrentBag<(int Index, TrackingFailureDto Failure)>();
        var parallel = new ParallelOptions { MaxDegreeOfParallelism = Math.Clamp(options.Value.MaxParallelRequests, 1, 16), CancellationToken = ct };

        await Parallel.ForEachAsync(Enumerable.Range(0, rows.Count), parallel, async (index, token) =>
        {
            var (carrier, row) = rows[index];
            var number = row.TrackingNumber!.Trim();
            try
            {
                replies[index] = await TrackerOf(carrier).TrackAsync(number, row.TicketNumber.ToString(CultureInfo.InvariantCulture), token);
            }
            catch (Exception ex) when (ex is HttpRequestException or TimeoutException || (ex is TaskCanceledException && !token.IsCancellationRequested))
            {
                logger.LogWarning(ex, "{Carrier} tracking failed for ticket {Ticket} airbill {TrackingNumber}.", carrier, row.TicketNumber, number);
                failures.Add((index, Failure(row, number, Format(ErrorMessages.UtilityTrackingCarrierUnavailable, CarrierName(carrier)))));
            }
        });

        var tracked = 0;
        foreach (var (index, reply) in replies.OrderBy(r => r.Key))
        {
            var (carrier, row) = rows[index];
            var number = row.TrackingNumber!.Trim();
            var message = await store.SaveTrackingAsync(carrier, row.TicketNumber, number, reply, options.Value.UserId, ct);
            if (string.IsNullOrWhiteSpace(message))
            {
                tracked++;
            }
            else
            {
                logger.LogWarning("Saving the {Carrier} reply of ticket {Ticket} airbill {TrackingNumber} failed: {Message}", carrier, row.TicketNumber, number, message);
                failures.Add((index, Failure(row, number, message.Trim())));
            }
        }

        return (tracked, failures.OrderBy(f => f.Index).Select(f => f.Failure).ToList());
    }

    private static TrackingFailureDto Failure(ShipmentTrackingRowDto row, string number, string message) =>
        new(row.TicketNumber, number, ProgramError, message);

    private static bool IsTrackable(ShipmentTrackingRowDto row) =>
        string.Equals(row.TrackIt?.Trim(), Trackable, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(row.TrackingNumber);

    /// <summary>The row's own carrier (a ticket search lists any carrier), else the searched one.</summary>
    private static string CarrierOf(ShipmentTrackingRowDto row, string? searched) =>
        string.IsNullOrWhiteSpace(row.CarrierCode) ? CarrierCode(searched) : CarrierCode(row.CarrierCode);

    private static string CarrierCode(string? carrier) =>
        string.Equals(carrier?.Trim(), Ups, StringComparison.OrdinalIgnoreCase) ? Ups : FedEx;

    private IShipmentTracker TrackerOf(string carrierCode) => carrierCode == Ups ? ups : fedEx;

    private static string CarrierName(string carrierCode) => carrierCode == Ups ? Carriers.Ups : Carriers.FedEx;

    private static string Format(string text, object value) => string.Format(CultureInfo.CurrentCulture, text, value);
}
