using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Acuative.InsideEdge.Application.Interfaces.Integrations;
using Acuative.InsideEdge.Integrations.Common;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.Integrations.FedEx;

/// <summary>
/// FedEx tracking through the Track API (POST /track/v1/trackingnumbers). The ticket number goes as the customer
/// transaction id, like the legacy SOAP CustomerTransactionId. A refused token is fetched again once.
/// </summary>
public sealed class FedExShipmentTracker(HttpClient http, FedExTokenProvider tokens, IOptions<FedExOptions> options) : IShipmentTracker
{
    private readonly FedExOptions _options = options.Value;

    public string Carrier => Carriers.FedEx;

    public bool IsConfigured => _options.IsConfigured;

    public async Task<TrackingResult> TrackAsync(string trackingNumber, string? reference = null, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(trackingNumber);
        if (!IsConfigured)
        {
            throw new InvalidOperationException("FedEx tracking is not configured.");
        }

        var number = trackingNumber.Trim();
        using var response = await SendAsync(number, reference, ct);
        if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.NotFound or HttpStatusCode.UnprocessableEntity)
        {
            var refused = await response.Content.ReadFromJsonAsync<FedExTrackReply>(CarrierJson.Options, ct);
            return refused?.Errors is [var error, ..]
                ? FedExTrackingMapper.Failed(number, error)
                : TrackingResult.Failed(number, Carriers.FedEx, FedExTrackingMapper.ErrorCode, "FedEx could not track the number.");
        }

        response.EnsureSuccessStatusCode();
        return FedExTrackingMapper.Map(number, await response.Content.ReadFromJsonAsync<FedExTrackReply>(CarrierJson.Options, ct));
    }

    private async Task<HttpResponseMessage> SendAsync(string number, string? reference, CancellationToken ct)
    {
        for (var attempt = 1; ; attempt++)
        {
            var token = await tokens.GetAsync(http, ct);
            using var request = new HttpRequestMessage(HttpMethod.Post, "track/v1/trackingnumbers")
            {
                Content = JsonContent.Create(new
                {
                    includeDetailedScans = _options.IncludeDetailedScans,
                    trackingInfo = new[] { new { trackingNumberInfo = new { trackingNumber = number } } },
                }),
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Headers.TryAddWithoutValidation("X-locale", _options.Locale);
            if (!string.IsNullOrWhiteSpace(reference))
            {
                request.Headers.TryAddWithoutValidation("x-customer-transaction-id", reference);
            }

            var response = await http.SendAsync(request, ct);
            if (response.StatusCode != HttpStatusCode.Unauthorized || attempt > 1)
            {
                return response;
            }

            response.Dispose();
            tokens.Invalidate(token);
        }
    }
}
