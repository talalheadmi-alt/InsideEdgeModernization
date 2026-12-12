namespace Acuative.InsideEdge.Application.Interfaces.Integrations;

/// <summary>
/// A carrier's answer for one tracking number, carrier neutral. <see cref="ErrorCode"/> is set when the carrier answered
/// but could not track the number (unknown number, freight, ...); transport and authentication failures throw instead.
/// Events are newest first, like the carriers return them.
/// </summary>
public sealed record TrackingResult(
    string TrackingNumber,
    string Carrier,
    string Status,
    DateTimeOffset? DeliveredAt,
    string? SignedBy,
    IReadOnlyList<TrackingEvent> Events)
{
    /// <summary>The latest event code (FedEx DL, PU, IT ...; UPS D, I, M, P, X).</summary>
    public string? StatusCode { get; init; }

    /// <summary>The number the carrier was asked about when it differs from the package number (UPS inquiry number).</summary>
    public string? InquiryNumber { get; init; }

    /// <summary>The carrier's unique id of the tracking number (FedEx trackingNumberUniqueId).</summary>
    public string? TrackingIdentifier { get; init; }

    /// <summary>The operating company code (FedEx FDXE, FDXG ...).</summary>
    public string? CarrierCode { get; init; }

    public string? CarrierDescription { get; init; }

    public string? ServiceCode { get; init; }

    public string? ServiceDescription { get; init; }

    /// <summary>Ship or pickup date, carrier local clock.</summary>
    public DateTime? ShipDate { get; init; }

    public int? PackageCount { get; init; }

    public DateTimeOffset? EstimatedDelivery { get; init; }

    public string? DeliveryLocation { get; init; }

    public int? DeliveryAttempts { get; init; }

    public string? ErrorCode { get; init; }

    public string? ErrorMessage { get; init; }

    public bool IsError => !string.IsNullOrWhiteSpace(ErrorCode);

    /// <summary>A carrier answer that the number cannot be tracked.</summary>
    public static TrackingResult Failed(string trackingNumber, string carrier, string errorCode, string? errorMessage) =>
        new(trackingNumber, carrier, "ERROR", null, null, []) { ErrorCode = errorCode, ErrorMessage = errorMessage };
}
