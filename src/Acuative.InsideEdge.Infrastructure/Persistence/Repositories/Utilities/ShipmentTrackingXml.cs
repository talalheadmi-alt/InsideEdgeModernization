using System.Globalization;
using System.Xml.Linq;
using Acuative.InsideEdge.Application.Interfaces.Integrations;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Utilities;

/// <summary>
/// Writes a carrier-neutral <see cref="TrackingResult"/> as the XML the legacy procedures read: the FedEx SOAP TrackReply
/// (usp_track_insert) and the UPS TrackResponse or Errors document (usp_track_insert_ups). The legacy TrackService
/// serialised the carriers' SOAP replies; the procedures only read the elements written here. Values are cut to the
/// widths of the track_shipment and track_shipment_detail columns they end in, and empty values are left out (NULL).
/// </summary>
internal static class ShipmentTrackingXml
{
    /// <summary>FedEx notification severity of a reply the procedure stores as tracked (exception_cd SUCCESS).</summary>
    public const string Success = "SUCCESS";

    /// <summary>FedEx notification severity of an untrackable number (exception_cd ERROR: no longer tracked).</summary>
    public const string Failure = "ERROR";

    /// <summary>The SOAP serializer's DateTime form with the carrier's offset (read by dbo.fc_convert_xmldatetime_to_sqldatetime).</summary>
    private const string OffsetTimestamp = "yyyy-MM-dd'T'HH:mm:sszzz";

    /// <summary>ShipTimestamp goes straight into the datetime column ship_date, so it has no offset.</summary>
    private const string LocalTimestamp = "yyyy-MM-dd'T'HH:mm:ss";

    public static string FedEx(int ticketNumber, TrackingResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        var detail = new XElement("TrackDetails",
            new XElement("Notification",
                Element("Severity", result.IsError ? Failure : Success, 20),
                Element("Message", result.IsError ? result.ErrorMessage : "Request was successfully processed.", 200)),
            Element("TrackingNumber", result.TrackingNumber, 50),
            Element("TrackingNumberUniqueIdentifier", result.TrackingIdentifier, 100),
            Element("CarrierCode", result.CarrierCode, 10),
            Element("OperatingCompanyOrCarrierDescription", result.CarrierDescription, 50),
            Element("ShipTimestamp", result.ShipDate?.ToString(LocalTimestamp, CultureInfo.InvariantCulture)),
            Element("PackageCount", result.PackageCount?.ToString(CultureInfo.InvariantCulture)),
            Element("EstimatedDeliveryTimestamp", result.EstimatedDelivery?.ToString(OffsetTimestamp, CultureInfo.InvariantCulture)),
            Element("DeliveryLocationDescription", result.DeliveryLocation, 100),
            Element("DeliveryAttempts", result.DeliveryAttempts?.ToString(CultureInfo.InvariantCulture)),
            Element("DeliverySignatureName", result.SignedBy, 200),
            result.IsError ? null : result.Events.Select(e => new XElement("Events",
                Element("Timestamp", e.Timestamp.ToString(OffsetTimestamp, CultureInfo.InvariantCulture)),
                Element("EventType", e.Code, 2),
                Element("EventDescription", e.Description, 200),
                Element("StatusExceptionCode", e.ExceptionCode, 20),
                Element("StatusExceptionDescription", e.ExceptionDescription, 100),
                Address(e, "StateOrProvinceCode"),
                Element("ArrivalLocation", e.Location, 50))));

        return new XElement("TrackReply",
                new XElement("TransactionDetail", new XElement("CustomerTransactionId", ticketNumber.ToString(CultureInfo.InvariantCulture))),
                new XElement("CompletedTrackDetails", detail))
            .ToString(SaveOptions.DisableFormatting);
    }

    public static string Ups(TrackingResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        if (result.IsError)
        {
            return new XElement("Errors",
                    new XElement("ErrorDetail",
                        new XElement("PrimaryErrorCode",
                            Element("Code", result.ErrorCode, 20),
                            Element("Description", result.ErrorMessage, 50))))
                .ToString(SaveOptions.DisableFormatting);
        }

        var activities = result.Events.Select((e, index) => new XElement("Activity",
            new XElement("Status", Element("Type", e.Code, 2), Element("Description", e.Description, 50)),
            Element("Date", e.Timestamp.ToString("yyyyMMdd", CultureInfo.InvariantCulture)),
            Element("Time", e.Timestamp.ToString("HHmmss", CultureInfo.InvariantCulture)),
            new XElement("ActivityLocation",
                Address(e, "StateProvinceCode"),
                index == 0 ? Element("Description", result.DeliveryLocation, 50) : null,
                index == 0 ? Element("SignedForByName", result.SignedBy, 50) : null)));

        return new XElement("TrackResponse",
                new XElement("Shipment",
                    new XElement("InquiryNumber", Element("Value", result.InquiryNumber ?? result.TrackingNumber, 50)),
                    new XElement("Service", Element("Code", result.ServiceCode, 10), Element("Description", result.ServiceDescription, 50)),
                    Element("PickupDate", result.ShipDate?.ToString("yyyyMMdd", CultureInfo.InvariantCulture)),
                    Element("NumberOfPackagingUnit", result.PackageCount?.ToString(CultureInfo.InvariantCulture)),
                    result.EstimatedDelivery is { } estimated
                        ? new XElement("DestinationPortDetail", new XElement("EstimatedArrival",
                            Element("Date", estimated.ToString("yyyyMMdd", CultureInfo.InvariantCulture))))
                        : null,
                    new XElement("Package", Element("TrackingNumber", result.TrackingNumber, 50), activities)))
            .ToString(SaveOptions.DisableFormatting);
    }

    /// <summary>The event address; the state goes to char(3), the zip and country to varchar(10).</summary>
    private static XElement Address(TrackingEvent e, string stateElement) =>
        new("Address",
            Element("City", e.City, 50),
            Element(stateElement, e.StateCode, 3),
            Element("PostalCode", e.PostalCode, 10),
            Element("CountryCode", e.CountryCode, 10));

    private static XElement? Element(string name, string? value, int maxLength = int.MaxValue)
    {
        var text = value?.Trim();
        return string.IsNullOrEmpty(text) ? null : new XElement(name, text.Length > maxLength ? text[..maxLength] : text);
    }
}
