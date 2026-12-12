namespace Acuative.InsideEdge.Application.Interfaces.Integrations;

/// <summary>One scan of a shipment. <see cref="Timestamp"/> keeps the carrier's local clock and offset.</summary>
public sealed record TrackingEvent(DateTimeOffset Timestamp, string Description, string? Location)
{
    /// <summary>The carrier event code (FedEx DL, PU ...; UPS D, I, M, P, X).</summary>
    public string? Code { get; init; }

    public string? City { get; init; }

    public string? StateCode { get; init; }

    public string? PostalCode { get; init; }

    public string? CountryCode { get; init; }

    public string? ExceptionCode { get; init; }

    public string? ExceptionDescription { get; init; }
}
