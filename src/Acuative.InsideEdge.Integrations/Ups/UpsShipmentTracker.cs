using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Acuative.InsideEdge.Application.Interfaces.Integrations;
using Acuative.InsideEdge.Integrations.Common;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.Integrations.Ups;

/// <summary>
/// UPS tracking through the Tracking API (GET /api/track/v1/details/{inquiryNumber}). A number UPS cannot track comes
/// back as 4xx with response.errors and is reported as an untrackable result. A refused token is fetched again once.
/// </summary>
public sealed class UpsShipmentTracker(HttpClient http, UpsTokenProvider tokens, IOptions<UpsOptions> options) : IShipmentTracker
{
    private readonly UpsOptions _options = options.Value;

    public string Carrier => Carriers.Ups;

    public bool IsConfigured => _options.IsConfigured;

    public async Task<TrackingResult> TrackAsync(string trackingNumber, string? reference = null, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(trackingNumber);
        if (!IsConfigured)
        {
            throw new InvalidOperationException("UPS tracking is not configured.");
        }

        var number = trackingNumber.Trim();
        using var response = await SendAsync(number, ct);
        if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.NotFound or HttpStatusCode.UnprocessableEntity)
        {
            var refused = await response.Content.ReadFromJsonAsync<UpsTrackReply>(CarrierJson.Options, ct);
            return refused?.Response?.Errors is [var error, ..]
                ? UpsTrackingMapper.Failed(number, error)
                : TrackingResult.Failed(number, Carriers.Ups, UpsTrackingMapper.ErrorCode, "UPS could not track the number.");
        }

        response.EnsureSuccessStatusCode();
        return UpsTrackingMapper.Map(number, await response.Content.ReadFromJsonAsync<UpsTrackReply>(CarrierJson.Options, ct));
    }

    private async Task<HttpResponseMessage> SendAsync(string number, CancellationToken ct)
    {
        for (var attempt = 1; ; attempt++)
        {
            var token = await tokens.GetAsync(http, ct);
            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                $"api/track/v1/details/{Uri.EscapeDataString(number)}?locale={Uri.EscapeDataString(_options.Locale)}&returnSignature=false");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Headers.TryAddWithoutValidation("transId", Guid.NewGuid().ToString("N"));
            request.Headers.TryAddWithoutValidation("transactionSrc", _options.TransactionSource);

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
