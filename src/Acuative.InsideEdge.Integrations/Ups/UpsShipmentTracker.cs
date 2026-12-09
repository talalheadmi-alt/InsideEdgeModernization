using Acuative.InsideEdge.Application.Interfaces.Integrations;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.Integrations.Ups;

public sealed class UpsShipmentTracker(HttpClient http, IOptions<UpsOptions> options) : IShipmentTracker
{
    private readonly HttpClient _http = http;
    private readonly UpsOptions _options = options.Value;

    public string Carrier => Carriers.Ups;

    public Task<TrackingResult> TrackAsync(string trackingNumber, CancellationToken ct = default)
        => throw new NotImplementedException();
}
