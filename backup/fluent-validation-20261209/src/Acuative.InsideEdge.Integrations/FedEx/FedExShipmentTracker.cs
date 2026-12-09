using Acuative.InsideEdge.Application.Interfaces.Integrations;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.Integrations.FedEx;

public sealed class FedExShipmentTracker(HttpClient http, IOptions<FedExOptions> options) : IShipmentTracker
{
    private readonly HttpClient _http = http;
    private readonly FedExOptions _options = options.Value;

    public string Carrier => Carriers.FedEx;

    public Task<TrackingResult> TrackAsync(string trackingNumber, CancellationToken ct = default)
        => throw new NotImplementedException();
}
