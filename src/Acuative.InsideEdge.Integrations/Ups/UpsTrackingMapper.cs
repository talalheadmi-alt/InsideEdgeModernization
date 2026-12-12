using System.Globalization;
using Acuative.InsideEdge.Application.Interfaces.Integrations;
using Acuative.InsideEdge.Integrations.Common;

namespace Acuative.InsideEdge.Integrations.Ups;

/// <summary>Maps a UPS Tracking API reply to the carrier-neutral <see cref="TrackingResult"/>.</summary>
internal static class UpsTrackingMapper
{
    /// <summary>usp_track_get_ticket_airbills stops tracking a UPS row whose exception code is numeric or ERROR.</summary>
    public const string ErrorCode = "ERROR";

    /// <summary>The deliveryDate type of the actual delivery; the others (SDD, RDD) are estimates.</summary>
    private const string Delivered = "DEL";

    public static TrackingResult Map(string trackingNumber, UpsTrackReply? reply)
    {
        if (reply?.Response?.Errors is [var error, ..])
        {
            return Failed(trackingNumber, error);
        }

        var shipment = reply?.TrackResponse?.Shipment?.FirstOrDefault();
        var package = shipment?.Package?.FirstOrDefault();
        if (shipment is null || package is null)
        {
            return shipment?.Warnings is [var warning, ..]
                ? Failed(trackingNumber, warning)
                : TrackingResult.Failed(trackingNumber, Carriers.Ups, ErrorCode, "UPS returned no tracking information.");
        }

        var events = (package.Activity ?? [])
            .Select(ToEvent)
            .OfType<TrackingEvent>()
            .ToList();
        var delivered = package.DeliveryDate?.FirstOrDefault(d => Is(d.Type, Delivered));
        var estimated = package.DeliveryDate?.FirstOrDefault(d => !Is(d.Type, Delivered));

        return new TrackingResult(
            CarrierJson.FirstText(package.TrackingNumber, trackingNumber)!,
            Carriers.Ups,
            CarrierJson.FirstText(package.CurrentStatus?.Description, events.FirstOrDefault()?.Description) ?? "UNKNOWN",
            delivered is null ? null : CarrierJson.ToClockTime(delivered.Date, package.DeliveryTime?.EndTime),
            CarrierJson.FirstText(package.DeliveryInformation?.ReceivedBy),
            events)
        {
            StatusCode = events.FirstOrDefault()?.Code,
            InquiryNumber = CarrierJson.FirstText(shipment.InquiryNumber),
            ServiceCode = CarrierJson.FirstText(package.Service?.Code),
            ServiceDescription = CarrierJson.FirstText(package.Service?.Description),
            ShipDate = CarrierJson.ToClockTime(shipment.PickupDate)?.DateTime,
            PackageCount = CarrierJson.ToInt(package.PackageCount),
            EstimatedDelivery = estimated is null ? null : CarrierJson.ToClockTime(estimated.Date),
            DeliveryLocation = CarrierJson.FirstText(package.DeliveryInformation?.Location),
        };
    }

    /// <summary>
    /// Keeps a numeric UPS error code (the legacy SOAP codes were numeric, e.g. 151018) and turns any other into ERROR,
    /// so the row stops being tracked either way; the message carries the original code.
    /// </summary>
    public static TrackingResult Failed(string trackingNumber, UpsMessage error)
    {
        var code = error.Code?.Trim() ?? string.Empty;
        var numeric = code.Length > 0 && long.TryParse(code, NumberStyles.None, CultureInfo.InvariantCulture, out _);
        var message = CarrierJson.FirstText(error.Message) ?? "UPS could not track the number.";
        return TrackingResult.Failed(trackingNumber, Carriers.Ups, numeric ? code : ErrorCode, numeric || code.Length == 0 ? message : $"{code} {message}");
    }

    private static TrackingEvent? ToEvent(UpsActivity activity)
    {
        if (CarrierJson.ToClockTime(activity.Date, activity.Time) is not { } timestamp)
        {
            return null;
        }

        var address = activity.Location?.Address;
        return new TrackingEvent(timestamp, CarrierJson.FirstText(activity.Status?.Description) ?? string.Empty, CarrierJson.FirstText(activity.Status?.Description))
        {
            Code = CarrierJson.FirstText(activity.Status?.Type),
            City = CarrierJson.FirstText(address?.City),
            StateCode = CarrierJson.FirstText(address?.StateProvince),
            PostalCode = CarrierJson.FirstText(address?.PostalCode),
            CountryCode = CarrierJson.FirstText(address?.CountryCode, address?.Country),
        };
    }

    private static bool Is(string? value, string expected) => string.Equals(value?.Trim(), expected, StringComparison.OrdinalIgnoreCase);
}
