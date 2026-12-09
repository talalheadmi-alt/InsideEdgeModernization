namespace Acuative.InsideEdge.Application.Interfaces.Integrations;

public sealed record TrackingEvent(DateTimeOffset Timestamp, string Description, string? Location);
