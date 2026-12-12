namespace Acuative.InsideEdge.Application.Utilities.Contracts;

/// <summary>The legacy Retrieve filters (usp_track_get_ticket_airbills). Carrier is FED or UPS.</summary>
public sealed record ShipmentTrackingSearch(string? Carrier, DateTime? FromDate, DateTime? ToDate, int? TicketNumber, int? ClientId, string? ContractCode);

public sealed record ShipmentTrackingRowDto(
    int? OrderNumber,
    int TicketNumber,
    string? Client,
    string? ContractCode,
    string? SiteName,
    string? StoreNumber,
    DateTime? DueDate,
    string? City,
    string? TrackingNumber,
    string? ShipCode,
    string? ShipDescription,
    DateTime? ShipDate,
    string? CurrentStatus,
    string? TrackIt,
    DateTime? StatusDate,
    string? LastLocation,
    DateTime? EstimatedDeliveryDate,
    string? DeliveryLocation,
    string? SignatureName,
    DateTime? LastUpdateDate,
    string? Notes,
    string? CarrierCode)
{
    /// <summary>The legacy Exception column (exception_cd: SUCCESS, ERROR, a carrier code or PROGRAM_ERROR).</summary>
    public string? ExceptionCode { get; init; }

    /// <summary>The legacy Delivery Attempts column.</summary>
    public int? DeliveryAttempts { get; init; }
}

/// <summary>One selected grid row: the product ticket and its airbill.</summary>
public sealed record TrackingKey(int TicketNumber, string? TrackingNumber);

/// <summary>
/// Update Tracking: the Retrieve filters the grid was loaded with and the selected rows. The server reloads the rows and
/// tracks only the selected ones that are still trackable (legacy: selected and is_track = 'YES').
/// </summary>
public sealed record UpdateTrackingRequest(ShipmentTrackingSearch? Search, IReadOnlyList<TrackingKey>? Selected);

/// <summary>A row the carrier call failed for (legacy exception_cd "PROGRAM_ERROR" shown in the grid, not saved).</summary>
public sealed record TrackingFailureDto(int TicketNumber, string TrackingNumber, string Code, string Message);

/// <summary>The reloaded grid after Update Tracking, how many rows were tracked and the rows that failed.</summary>
public sealed record UpdateTrackingResult(IReadOnlyList<ShipmentTrackingRowDto> Rows, int Tracked, IReadOnlyList<TrackingFailureDto> Failures);

/// <summary>One automatic run of a carrier (legacy "Auto" and "Auto UPS" modes).</summary>
public sealed record AutomaticTrackingSummary(string Carrier, int Found, int Tracked, int Failed);
