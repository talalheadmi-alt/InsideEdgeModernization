using Acuative.InsideEdge.Application.Interfaces.Integrations;
using Acuative.InsideEdge.Integrations.Common;

namespace Acuative.InsideEdge.Integrations.FedEx;

/// <summary>Maps a FedEx Track API reply to the carrier-neutral <see cref="TrackingResult"/>.</summary>
internal static class FedExTrackingMapper
{
    /// <summary>The code usp_track_get_ticket_airbills treats as "not trackable any more" (the SOAP severity ERROR).</summary>
    public const string ErrorCode = "ERROR";

    /// <summary>The SOAP OperatingCompanyOrCarrierDescription of the operating company codes.</summary>
    private static readonly Dictionary<string, string> OperatingCompanies = new(StringComparer.OrdinalIgnoreCase)
    {
        ["FDXE"] = "FedEx Express",
        ["FDXG"] = "FedEx Ground",
        ["FXSP"] = "FedEx SmartPost",
        ["FDXC"] = "FedEx Custom Critical",
        ["FXFR"] = "FedEx Freight",
    };

    public static TrackingResult Map(string trackingNumber, FedExTrackReply? reply)
    {
        if (reply?.Errors is [var error, ..])
        {
            return Failed(trackingNumber, error);
        }

        var track = reply?.Output?.CompleteTrackResults?.FirstOrDefault()?.TrackResults?.FirstOrDefault();
        if (track is null)
        {
            return TrackingResult.Failed(trackingNumber, Carriers.FedEx, ErrorCode, "FedEx returned no tracking information.");
        }

        var number = CarrierJson.FirstText(track.TrackingNumberInfo?.TrackingNumber, trackingNumber)!;
        if (track.Error is { } trackError)
        {
            return Failed(number, trackError);
        }

        var events = (track.ScanEvents ?? [])
            .Select(ToEvent)
            .OfType<TrackingEvent>()
            .OrderByDescending(e => e.Timestamp)
            .ToList();
        var carrierCode = track.TrackingNumberInfo?.CarrierCode?.Trim();

        return new TrackingResult(
            number,
            Carriers.FedEx,
            CarrierJson.FirstText(track.LatestStatusDetail?.Description, track.LatestStatusDetail?.StatusByLocale, events.FirstOrDefault()?.Description) ?? "UNKNOWN",
            DateOf(track, "ACTUAL_DELIVERY"),
            CarrierJson.FirstText(track.DeliveryDetails?.ReceivedByName),
            events)
        {
            StatusCode = CarrierJson.FirstText(track.LatestStatusDetail?.Code, events.FirstOrDefault()?.Code),
            TrackingIdentifier = CarrierJson.FirstText(track.TrackingNumberInfo?.TrackingNumberUniqueId),
            CarrierCode = carrierCode,
            CarrierDescription = carrierCode is not null && OperatingCompanies.TryGetValue(carrierCode, out var company)
                ? company
                : CarrierJson.FirstText(track.ServiceDetail?.Description),
            ServiceCode = CarrierJson.FirstText(track.ServiceDetail?.Type),
            ServiceDescription = CarrierJson.FirstText(track.ServiceDetail?.Description),
            ShipDate = (DateOf(track, "SHIP") ?? DateOf(track, "ACTUAL_PICKUP") ?? DateOf(track, "ACTUAL_TENDER"))?.DateTime,
            PackageCount = CarrierJson.ToInt(track.PackageDetails?.Count),
            EstimatedDelivery = DateOf(track, "ESTIMATED_DELIVERY") ?? CarrierJson.ToTimestamp(track.EstimatedDeliveryTimeWindow?.Window?.Ends),
            DeliveryLocation = CarrierJson.FirstText(track.DeliveryDetails?.LocationDescription),
            DeliveryAttempts = CarrierJson.ToInt(track.DeliveryDetails?.DeliveryAttempts),
        };
    }

    public static TrackingResult Failed(string trackingNumber, FedExError error) =>
        TrackingResult.Failed(trackingNumber, Carriers.FedEx, ErrorCode, CarrierJson.FirstText(error.Message, error.Code) ?? "FedEx could not track the number.");

    private static TrackingEvent? ToEvent(FedExScanEvent scan) =>
        CarrierJson.ToTimestamp(scan.Date) is { } timestamp
            ? new TrackingEvent(timestamp, CarrierJson.FirstText(scan.EventDescription) ?? string.Empty, CarrierJson.FirstText(scan.LocationType))
            {
                Code = CarrierJson.FirstText(scan.EventType),
                City = CarrierJson.FirstText(scan.ScanLocation?.City),
                StateCode = CarrierJson.FirstText(scan.ScanLocation?.StateOrProvinceCode),
                PostalCode = CarrierJson.FirstText(scan.ScanLocation?.PostalCode),
                CountryCode = CarrierJson.FirstText(scan.ScanLocation?.CountryCode),
                ExceptionCode = CarrierJson.FirstText(scan.ExceptionCode),
                ExceptionDescription = CarrierJson.FirstText(scan.ExceptionDescription),
            }
            : null;

    private static DateTimeOffset? DateOf(FedExTrackResult track, string type) =>
        CarrierJson.ToTimestamp(track.DateAndTimes?.FirstOrDefault(d => string.Equals(d.Type, type, StringComparison.OrdinalIgnoreCase))?.DateTime);
}
