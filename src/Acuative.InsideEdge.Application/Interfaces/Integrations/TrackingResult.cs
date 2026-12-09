namespace Acuative.InsideEdge.Application.Interfaces.Integrations;

public sealed record TrackingResult(
    string TrackingNumber,
    string Carrier,
    string Status,
    DateTimeOffset? DeliveredAt,
    string? SignedBy,
    IReadOnlyList<TrackingEvent> Events);
