namespace Acuative.InsideEdge.Application.Interfaces.Integrations;

/// <summary>A carrier tracking API, resolved by key (<see cref="Carriers"/>).</summary>
public interface IShipmentTracker
{
    string Carrier { get; }

    /// <summary>The integration is enabled and has its endpoint and credentials.</summary>
    bool IsConfigured { get; }

    /// <summary>
    /// Tracks one number. A number the carrier cannot track comes back as <see cref="TrackingResult.IsError"/>;
    /// an unreachable carrier or rejected credentials throw <see cref="HttpRequestException"/>.
    /// </summary>
    Task<TrackingResult> TrackAsync(string trackingNumber, string? reference = null, CancellationToken ct = default);
}
