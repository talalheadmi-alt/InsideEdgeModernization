using System.Net;
using Acuative.InsideEdge.Application.Interfaces.Integrations;
using Acuative.InsideEdge.Integrations.Ups;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.UnitTests.Integrations;

/// <summary>
/// The UPS Tracking API client behind Shipment Tracking's Update Tracking: OAuth token (Basic credentials), request
/// shape, reply mapping to the fields usp_track_insert_ups stores, UPS error codes, an expired token and an outage.
/// </summary>
public sealed class UpsShipmentTrackerTests
{
    private const string Token = """{"access_token":"ups-1","token_type":"Bearer","expires_in":"14399"}""";

    private const string Delivered = """
        {
          "trackResponse": {
            "shipment": [{
              "inquiryNumber": "1Z999AA10123456784",
              "pickupDate": "20260502",
              "package": [{
                "trackingNumber": "1Z999AA10123456784",
                "deliveryDate": [{ "type": "DEL", "date": "20260504" }],
                "deliveryTime": { "type": "DEL", "endTime": "101530" },
                "activity": [
                  { "location": { "address": { "city": "DALLAS", "stateProvince": "TX", "postalCode": "75201", "countryCode": "US" } },
                    "status": { "type": "D", "description": "DELIVERED", "code": "FS" }, "date": "20260504", "time": "101530" },
                  { "location": { "address": { "city": "MEMPHIS", "stateProvince": "TN", "country": "US" } },
                    "status": { "type": "P", "description": "Pickup Scan" }, "date": "20260502", "time": "80000" },
                  { "status": { "type": "X", "description": "No date" } }
                ],
                "currentStatus": { "description": "Delivered", "code": "011" },
                "packageCount": 1,
                "service": { "code": "003", "description": "UPS Ground" },
                "deliveryInformation": { "receivedBy": "SMITH", "location": "Front Door" }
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
        var tracker = Tracker(new UpsOptions { Enabled = true, BaseUrl = "https://onlinetools.ups.com", ClientId = "client" });

        Assert.False(tracker.IsConfigured);
        await Assert.ThrowsAsync<InvalidOperationException>(() => tracker.TrackAsync("1Z1"));
        Assert.Empty(_handler.Requests);
    }

    [Fact]
    public async Task Delivered_package_is_mapped_to_what_usp_track_insert_ups_stores()
    {
        Answer(HttpStatusCode.OK, Delivered);

        var result = await Tracker().TrackAsync("1Z999AA10123456784");

        Assert.False(result.IsError);
        Assert.Equal(Carriers.Ups, result.Carrier);
        Assert.Equal("1Z999AA10123456784", result.TrackingNumber);
        Assert.Equal("1Z999AA10123456784", result.InquiryNumber);
        Assert.Equal("Delivered", result.Status);
        Assert.Equal("D", result.StatusCode);
        Assert.Equal(new DateTimeOffset(2026, 5, 4, 10, 15, 30, TimeSpan.Zero), result.DeliveredAt);
        Assert.Null(result.EstimatedDelivery);
        Assert.Equal("SMITH", result.SignedBy);
        Assert.Equal("Front Door", result.DeliveryLocation);
        Assert.Equal("003", result.ServiceCode);
        Assert.Equal("UPS Ground", result.ServiceDescription);
        Assert.Equal(new DateTime(2026, 5, 2), result.ShipDate);
        Assert.Equal(1, result.PackageCount);

        Assert.Collection(
            result.Events,
            e =>
            {
                Assert.Equal("D", e.Code);
                Assert.Equal("DELIVERED", e.Description);
                Assert.Equal("TX", e.StateCode);
                Assert.Equal("75201", e.PostalCode);
                Assert.Equal("US", e.CountryCode);
            },
            e =>
            {
                Assert.Equal(new DateTimeOffset(2026, 5, 2, 8, 0, 0, TimeSpan.Zero), e.Timestamp);
                Assert.Equal("US", e.CountryCode);
            });
    }

    [Fact]
    public async Task Package_in_transit_has_an_estimate_and_no_delivery()
    {
        Answer(HttpStatusCode.OK, """
            {"trackResponse":{"shipment":[{"inquiryNumber":"1Z2","package":[{"trackingNumber":"1Z2",
            "deliveryDate":[{"type":"SDD","date":"20260506"}],"currentStatus":{"description":"In Transit"},
            "activity":[{"status":{"type":"I","description":"Departed from Facility"},"date":"20260503","time":"221500"}]}]}]}}
            """);

        var result = await Tracker().TrackAsync("1Z2");

        Assert.False(result.IsError);
        Assert.Null(result.DeliveredAt);
        Assert.Equal(new DateTimeOffset(2026, 5, 6, 0, 0, 0, TimeSpan.Zero), result.EstimatedDelivery);
        Assert.Equal("In Transit", result.Status);
        Assert.Equal("I", result.StatusCode);
    }

    [Fact]
    public async Task Track_request_carries_the_token_transaction_headers_and_locale()
    {
        Answer(HttpStatusCode.OK, Delivered);

        await Tracker().TrackAsync(" 1Z999AA10123456784 ");

        var (tokenRequest, tokenBody) = _handler.Requests[0];
        Assert.Equal("https://onlinetools.ups.com/security/v1/oauth/token", tokenRequest.RequestUri!.ToString());
        Assert.Equal("Basic", tokenRequest.Headers.Authorization!.Scheme);
        Assert.Equal(Convert.ToBase64String("client:secret"u8.ToArray()), tokenRequest.Headers.Authorization.Parameter);
        Assert.Equal("grant_type=client_credentials", tokenBody);

        var track = _handler.Requests[1].Request;
        Assert.Equal(HttpMethod.Get, track.Method);
        Assert.Equal("https://onlinetools.ups.com/api/track/v1/details/1Z999AA10123456784?locale=en_US&returnSignature=false", track.RequestUri!.ToString());
        Assert.Equal("ups-1", track.Headers.Authorization!.Parameter);
        Assert.Equal("InsideEdge", Assert.Single(track.Headers.GetValues("transactionSrc")));
        Assert.Equal(32, Assert.Single(track.Headers.GetValues("transId")).Length);
    }

    [Fact]
    public async Task Token_lifetime_given_as_text_is_honoured()
    {
        Answer(HttpStatusCode.OK, Delivered);
        var tracker = Tracker();

        await tracker.TrackAsync("1Z1");
        _clock.Now = _clock.Now.AddHours(3);
        await tracker.TrackAsync("1Z2");
        Assert.Single(_handler.To("/security/v1/oauth/token"));

        _clock.Now = _clock.Now.AddHours(1);
        await tracker.TrackAsync("1Z3");
        Assert.Equal(2, _handler.To("/security/v1/oauth/token").Count());
    }

    [Fact]
    public async Task Rejected_token_is_refreshed_once_and_the_request_retried()
    {
        var calls = 0;
        _handler.On(HttpMethod.Post, "/security/v1/oauth/token", HttpStatusCode.OK, Token)
            .On(HttpMethod.Get, "/api/track/v1/details/", () =>
                CarrierHandler.Json(++calls == 1 ? HttpStatusCode.Unauthorized : HttpStatusCode.OK, calls == 1 ? "{}" : Delivered));

        var result = await Tracker().TrackAsync("1Z999AA10123456784");

        Assert.False(result.IsError);
        Assert.Equal(2, calls);
        Assert.Equal(2, _handler.To("/security/v1/oauth/token").Count());
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.Forbidden)]
    public async Task Server_failure_is_an_outage(HttpStatusCode status)
    {
        Answer(status, "{}");

        await Assert.ThrowsAsync<HttpRequestException>(() => Tracker().TrackAsync("1Z1"));
    }

    [Fact]
    public async Task Refused_credentials_are_an_outage()
    {
        _handler.On(HttpMethod.Post, "/security/v1/oauth/token", HttpStatusCode.Unauthorized, "{}");

        var error = await Assert.ThrowsAsync<HttpRequestException>(() => Tracker().TrackAsync("1Z1"));

        Assert.Equal(HttpStatusCode.Unauthorized, error.StatusCode);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task Numeric_ups_error_code_is_kept_for_the_procedure(HttpStatusCode status)
    {
        Answer(status, """{"response":{"errors":[{"code":"151018","message":"Invalid tracking number"}]}}""");

        var result = await Tracker().TrackAsync("1Z999");

        Assert.True(result.IsError);
        Assert.Equal("151018", result.ErrorCode);
        Assert.Equal("Invalid tracking number", result.ErrorMessage);
        Assert.Equal("1Z999", result.TrackingNumber);
    }

    [Fact]
    public async Task Text_ups_error_code_becomes_error_with_the_code_in_the_message()
    {
        Answer(HttpStatusCode.BadRequest, """{"response":{"errors":[{"code":"TV0001","message":"Missing inquiry number"}]}}""");

        var result = await Tracker().TrackAsync("1Z999");

        Assert.Equal("ERROR", result.ErrorCode);
        Assert.Equal("TV0001 Missing inquiry number", result.ErrorMessage);
    }

    [Fact]
    public async Task Refused_number_without_details_is_an_error_result()
    {
        Answer(HttpStatusCode.UnprocessableEntity, "{}");

        var result = await Tracker().TrackAsync("1Z999");

        Assert.True(result.IsError);
        Assert.Equal("UPS could not track the number.", result.ErrorMessage);
    }

    [Fact]
    public async Task Shipment_with_only_a_warning_is_an_error_result()
    {
        Answer(HttpStatusCode.OK, """{"trackResponse":{"shipment":[{"inquiryNumber":"1Z999","warnings":[{"code":"TW0001","message":"Tracking Information Not Found"}]}]}}""");

        var result = await Tracker().TrackAsync("1Z999");

        Assert.True(result.IsError);
        Assert.Equal("TW0001 Tracking Information Not Found", result.ErrorMessage);
    }

    [Fact]
    public async Task Empty_reply_is_an_error_result()
    {
        Answer(HttpStatusCode.OK, """{"trackResponse":{"shipment":[]}}""");

        var result = await Tracker().TrackAsync("1Z999");

        Assert.True(result.IsError);
        Assert.Equal("UPS returned no tracking information.", result.ErrorMessage);
    }

    private void Answer(HttpStatusCode status, string json) =>
        _handler.On(HttpMethod.Post, "/security/v1/oauth/token", HttpStatusCode.OK, Token)
            .On(HttpMethod.Get, "/api/track/v1/details/", status, json);

    private UpsShipmentTracker Tracker(UpsOptions? options = null)
    {
        options ??= new UpsOptions { Enabled = true, BaseUrl = "https://onlinetools.ups.com", ClientId = "client", ClientSecret = "secret" };
        var wrapped = Options.Create(options);
        var http = new HttpClient(_handler, disposeHandler: false) { BaseAddress = new Uri("https://onlinetools.ups.com/") };
        return new UpsShipmentTracker(http, new UpsTokenProvider(wrapped, _clock), wrapped);
    }
}
