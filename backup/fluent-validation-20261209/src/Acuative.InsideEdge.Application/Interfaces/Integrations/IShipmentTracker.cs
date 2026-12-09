namespace Acuative.InsideEdge.Application.Interfaces.Integrations;

public interface IShipmentTracker
{
    string Carrier { get; }

    Task<TrackingResult> TrackAsync(string trackingNumber, CancellationToken ct = default);
}
