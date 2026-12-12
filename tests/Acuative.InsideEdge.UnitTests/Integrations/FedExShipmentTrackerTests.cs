using System.Net;
using Acuative.InsideEdge.Application.Interfaces.Integrations;
using Acuative.InsideEdge.Integrations.FedEx;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.UnitTests.Integrations;

/// <summary>
/// The FedEx Track API client behind Shipment Tracking's Update Tracking: OAuth token, request shape, reply mapping to
/// the fields usp_track_insert stores, untrackable numbers, an expired token and an outage.
/// </summary>
public sealed class FedExShipmentTrackerTests
{
    private const string Token = """{"access_token":"tok-1","token_type":"bearer","expires_in":3600}""";

    private const string Delivered = """
        {
          "output": {
            "completeTrackResults": [{
              "trackingNumber": "794600000001",
              "trackResults": [{
                "trackingNumberInfo": { "trackingNumber": "794600000001", "trackingNumberUniqueId": "12026~794600000001~FDEG", "carrierCode": "FDXE" },
                "latestStatusDetail": { "code": "DL", "statusByLocale": "Delivered", "description": "Delivered" },
                "dateAndTimes": [
                  { "type": "ACTUAL_DELIVERY", "dateTime": "2026-05-04T10:15:30-05:00" },
                  { "type": "SHIP", "dateTime": "2026-05-02T07:30:00-05:00" }
                ],
                "packageDetails": { "count": "2" },
                "serviceDetail": { "type": "FEDEX_GROUND", "description": "FedEx Ground" },
                "deliveryDetails": { "receivedByName": "J.SMITH", "locationDescription": "Front desk", "deliveryAttempts": "1" },
                "estimatedDeliveryTimeWindow": { "window": { "ends": "2026-05-04T17:00:00-05:00" } },
                "scanEvents": [
                  { "date": "2026-05-02T08:00:00-05:00", "eventType": "PU", "eventDescription": "Picked up",
                    "scanLocation": { "city": "MEMPHIS", "stateOrProvinceCode": "TN", "postalCode": "38118", "countryCode": "US" }, "locationType": "PICKUP_LOCATION" },
                  { "date": "2026-05-04T10:15:30-05:00", "eventType": "DL", "eventDescription": "Delivered",
                    "exceptionCode": "", "scanLocation": { "city": "DALLAS", "stateOrProvinceCode": "TX", "postalCode": "75201", "countryCode": "US" }, "locationType": "DELIVERY_LOCATION" },
                  { "date": "not a date", "eventType": "XX", "eventDescription": "Ignored" }
                ]
              }]
            }]
          }
        }
        """;

    private readonly CarrierHandler _handler = new();
    private readonly MovingClock _clock = new(new DateTimeOffset(2026, 5, 4, 12, 0, 0, TimeSpan.Zero));

    [Fact]
    public async Task Not_configured_tracker_reports_it_and_refuses_to_track()
    {
        var tracker = Tracker(new FedExOptions { Enabled = true, BaseUrl = "https://apis.fedex.com" });

        Assert.False(tracker.IsConfigured);
        await Assert.ThrowsAsync<InvalidOperationException>(() => tracker.TrackAsync("794600000001"));
        Assert.Empty(_handler.Requests);
    }

    [Theory]
    [InlineData(false, "https://apis.fedex.com", "id", "secret")]
    [InlineData(true, "", "id", "secret")]
    [InlineData(true, "apis.fedex.com", "id", "secret")]
    [InlineData(true, "https://apis.fedex.com", "", "secret")]
    [InlineData(true, "https://apis.fedex.com", "id", " ")]
    public void Tracker_is_configured_only_when_enabled_with_an_address_and_credentials(bool enabled, string baseUrl, string clientId, string secret) =>
        Assert.False(new FedExOptions { Enabled = enabled, BaseUrl = baseUrl, ClientId = clientId, ClientSecret = secret }.IsConfigured);

    [Fact]
    public async Task Delivered_shipment_is_mapped_to_what_usp_track_insert_stores()
    {
        _handler.On(HttpMethod.Post, "/oauth/token", HttpStatusCode.OK, Token)
            .On(HttpMethod.Post, "/track/v1/trackingnumbers", HttpStatusCode.OK, Delivered);

        var result = await Tracker().TrackAsync(" 794600000001 ", "7001");

        Assert.False(result.IsError);
        Assert.Equal("794600000001", result.TrackingNumber);
        Assert.Equal(Carriers.FedEx, result.Carrier);
        Assert.Equal("Delivered", result.Status);
        Assert.Equal("DL", result.StatusCode);
        Assert.Equal(new DateTimeOffset(2026, 5, 4, 10, 15, 30, TimeSpan.FromHours(-5)), result.DeliveredAt);
        Assert.Equal("J.SMITH", result.SignedBy);
        Assert.Equal("12026~794600000001~FDEG", result.TrackingIdentifier);
        Assert.Equal("FDXE", result.CarrierCode);
        Assert.Equal("FedEx Express", result.CarrierDescription);
        Assert.Equal("FEDEX_GROUND", result.ServiceCode);
        Assert.Equal(new DateTime(2026, 5, 2, 7, 30, 0), result.ShipDate);
        Assert.Equal(2, result.PackageCount);
        Assert.Equal(new DateTimeOffset(2026, 5, 4, 17, 0, 0, TimeSpan.FromHours(-5)), result.EstimatedDelivery);
        Assert.Equal("Front desk", result.DeliveryLocation);
        Assert.Equal(1, result.DeliveryAttempts);

        Assert.Collection(
            result.Events,
            e =>
            {
                Assert.Equal("DL", e.Code);
                Assert.Equal("Delivered", e.Description);
                Assert.Equal("DALLAS", e.City);
                Assert.Equal("TX", e.StateCode);
                Assert.Null(e.ExceptionCode);
            },
            e => Assert.Equal("PU", e.Code));
    }

    [Fact]
    public async Task Track_request_carries_the_token_locale_reference_and_number()
    {
        _handler.On(HttpMethod.Post, "/oauth/token", HttpStatusCode.OK, Token)
            .On(HttpMethod.Post, "/track/v1/trackingnumbers", HttpStatusCode.OK, Delivered);

        await Tracker().TrackAsync("794600000001", "7001");

        var (tokenRequest, tokenBody) = _handler.Requests[0];
        Assert.Equal("https://apis.fedex.com/oauth/token", tokenRequest.RequestUri!.ToString());
        Assert.Contains("grant_type=client_credentials", tokenBody, StringComparison.Ordinal);
        Assert.Contains("client_id=client", tokenBody, StringComparison.Ordinal);
        Assert.Contains("client_secret=secret", tokenBody, StringComparison.Ordinal);

        var (track, body) = _handler.Requests[1];
        Assert.Equal("https://apis.fedex.com/track/v1/trackingnumbers", track.RequestUri!.ToString());
        Assert.Equal("Bearer", track.Headers.Authorization!.Scheme);
        Assert.Equal("tok-1", track.Headers.Authorization.Parameter);
        Assert.Equal("en_US", Assert.Single(track.Headers.GetValues("X-locale")));
        Assert.Equal("7001", Assert.Single(track.Headers.GetValues("x-customer-transaction-id")));
        Assert.Contains("\"includeDetailedScans\":true", body, StringComparison.Ordinal);
        Assert.Contains("\"trackingNumber\":\"794600000001\"", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Token_is_reused_until_a_minute_before_it_expires()
    {
        _handler.On(HttpMethod.Post, "/oauth/token", HttpStatusCode.OK, Token)
            .On(HttpMethod.Post, "/track/v1/trackingnumbers", HttpStatusCode.OK, Delivered);
        var tracker = Tracker();

        await tracker.TrackAsync("1");
        _clock.Now = _clock.Now.AddMinutes(58);
        await tracker.TrackAsync("2");
        Assert.Single(_handler.To("/oauth/token"));

        _clock.Now = _clock.Now.AddMinutes(1).AddSeconds(1);
        await tracker.TrackAsync("3");
        Assert.Equal(2, _handler.To("/oauth/token").Count());
    }

    [Fact]
    public async Task Rejected_token_is_refreshed_once_and_the_request_retried()
    {
        var calls = 0;
        _handler.On(HttpMethod.Post, "/oauth/token", HttpStatusCode.OK, Token)
            .On(HttpMethod.Post, "/track/v1/trackingnumbers", () =>
                CarrierHandler.Json(++calls == 1 ? HttpStatusCode.Unauthorized : HttpStatusCode.OK, calls == 1 ? "{}" : Delivered));

        var result = await Tracker().TrackAsync("794600000001");

        Assert.False(result.IsError);
        Assert.Equal(2, _handler.To("/oauth/token").Count());
        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task Rejected_token_twice_is_an_outage()
    {
        _handler.On(HttpMethod.Post, "/oauth/token", HttpStatusCode.OK, Token)
            .On(HttpMethod.Post, "/track/v1/trackingnumbers", HttpStatusCode.Unauthorized, "{}");

        await Assert.ThrowsAsync<HttpRequestException>(() => Tracker().TrackAsync("794600000001"));
        Assert.Equal(2, _handler.To("/track/v1/trackingnumbers").Count());
    }

    [Fact]
    public async Task Refused_credentials_are_an_outage()
    {
        _handler.On(HttpMethod.Post, "/oauth/token", HttpStatusCode.Unauthorized, """{"errors":[{"code":"NOT.AUTHORIZED.ERROR"}]}""");

        var error = await Assert.ThrowsAsync<HttpRequestException>(() => Tracker().TrackAsync("794600000001"));

        Assert.Equal(HttpStatusCode.Unauthorized, error.StatusCode);
        Assert.Empty(_handler.To("/track/v1/trackingnumbers"));
    }

    [Fact]
    public async Task Token_reply_without_a_token_is_an_outage()
    {
        _handler.On(HttpMethod.Post, "/oauth/token", HttpStatusCode.OK, """{"token_type":"bearer"}""");

        await Assert.ThrowsAsync<HttpRequestException>(() => Tracker().TrackAsync("794600000001"));
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.Forbidden)]
    public async Task Server_failure_is_an_outage(HttpStatusCode status)
    {
        _handler.On(HttpMethod.Post, "/oauth/token", HttpStatusCode.OK, Token)
            .On(HttpMethod.Post, "/track/v1/trackingnumbers", status, "{}");

        await Assert.ThrowsAsync<HttpRequestException>(() => Tracker().TrackAsync("794600000001"));
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.UnprocessableEntity)]
    public async Task Refused_number_is_an_error_result(HttpStatusCode status)
    {
        _handler.On(HttpMethod.Post, "/oauth/token", HttpStatusCode.OK, Token)
            .On(HttpMethod.Post, "/track/v1/trackingnumbers", status, """{"errors":[{"code":"TRACKING.TRACKINGNUMBER.INVALID","message":"Please provide a valid tracking number."}]}""");

        var result = await Tracker().TrackAsync("123");

        Assert.True(result.IsError);
        Assert.Equal("ERROR", result.ErrorCode);
        Assert.Equal("Please provide a valid tracking number.", result.ErrorMessage);
        Assert.Equal("123", result.TrackingNumber);
    }

    [Fact]
    public async Task Refused_number_without_details_is_an_error_result()
    {
        _handler.On(HttpMethod.Post, "/oauth/token", HttpStatusCode.OK, Token)
            .On(HttpMethod.Post, "/track/v1/trackingnumbers", HttpStatusCode.BadRequest, "{}");

        var result = await Tracker().TrackAsync("123");

        Assert.True(result.IsError);
        Assert.Equal("FedEx could not track the number.", result.ErrorMessage);
    }

    [Fact]
    public async Task Number_not_found_inside_a_successful_reply_is_an_error_result()
    {
        _handler.On(HttpMethod.Post, "/oauth/token", HttpStatusCode.OK, Token)
            .On(HttpMethod.Post, "/track/v1/trackingnumbers", HttpStatusCode.OK, """
                {"output":{"completeTrackResults":[{"trackingNumber":"123","trackResults":[{"trackingNumberInfo":{"trackingNumber":"123"},
                "error":{"code":"TRACKING.TRACKINGNUMBER.NOTFOUND","message":"Tracking number cannot be found."}}]}]}}
                """);

        var result = await Tracker().TrackAsync("123");

        Assert.True(result.IsError);
        Assert.Equal("Tracking number cannot be found.", result.ErrorMessage);
    }

    [Fact]
    public async Task Empty_reply_is_an_error_result()
    {
        _handler.On(HttpMethod.Post, "/oauth/token", HttpStatusCode.OK, Token)
            .On(HttpMethod.Post, "/track/v1/trackingnumbers", HttpStatusCode.OK, """{"output":{"completeTrackResults":[]}}""");

        var result = await Tracker().TrackAsync("123");

        Assert.True(result.IsError);
        Assert.Equal("FedEx returned no tracking information.", result.ErrorMessage);
    }

    private FedExShipmentTracker Tracker(FedExOptions? options = null)
    {
        options ??= new FedExOptions { Enabled = true, BaseUrl = "https://apis.fedex.com", ClientId = "client", ClientSecret = "secret" };
        var wrapped = Options.Create(options);
        var http = new HttpClient(_handler, disposeHandler: false) { BaseAddress = new Uri("https://apis.fedex.com/") };
        return new FedExShipmentTracker(http, new FedExTokenProvider(wrapped, _clock), wrapped);
    }
}
