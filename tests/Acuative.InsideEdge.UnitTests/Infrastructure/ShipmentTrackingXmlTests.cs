using System.Xml.Linq;
using Acuative.InsideEdge.Application.Interfaces.Integrations;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Utilities;

namespace Acuative.InsideEdge.UnitTests.Infrastructure;

/// <summary>
/// The XML handed to usp_track_insert (FedEx TrackReply) and usp_track_insert_ups (UPS TrackResponse or Errors): every
/// element the procedures read, cut to the track_shipment and track_shipment_detail column widths, empty values left out.
/// </summary>
public sealed class ShipmentTrackingXmlTests
{
    private static readonly TimeSpan Central = TimeSpan.FromHours(-5);

    private static readonly TrackingEvent Delivered = new(new DateTimeOffset(2026, 5, 4, 10, 15, 30, Central), "Delivered", "DALLAS, TX")
    {
        Code = "DL",
        City = "DALLAS",
        StateCode = "TX",
        PostalCode = "75201",
        CountryCode = "US",
    };

    private static readonly TrackingEvent PickedUp = new(new DateTimeOffset(2026, 5, 2, 8, 0, 0, Central), "Picked up", "MEMPHIS, TN")
    {
        Code = "PU",
        City = "MEMPHIS",
        StateCode = "TN",
        ExceptionCode = "  ",
    };

    private static readonly TrackingResult FedExDelivered = new(
        "794600000001", "FedEx", "Delivered", Delivered.Timestamp, "J.SMITH", [Delivered, PickedUp])
    {
        StatusCode = "DL",
        TrackingIdentifier = "12026~794600000001~FDEG",
        CarrierCode = "FDXE",
        CarrierDescription = "FedEx Express",
        ShipDate = new DateTime(2026, 5, 2, 7, 30, 0),
        PackageCount = 2,
        EstimatedDelivery = new DateTimeOffset(2026, 5, 4, 17, 0, 0, Central),
        DeliveryLocation = "Front desk",
        DeliveryAttempts = 1,
    };

    [Fact]
    public void FedEx_reply_holds_every_element_usp_track_insert_reads()
    {
        var reply = XElement.Parse(ShipmentTrackingXml.FedEx(7001, FedExDelivered));

        Assert.Equal("TrackReply", reply.Name.LocalName);
        Assert.Equal("7001", Text(reply, "TransactionDetail", "CustomerTransactionId"));
        var detail = reply.Element("CompletedTrackDetails")!.Element("TrackDetails")!;
        Assert.Equal("SUCCESS", Text(detail, "Notification", "Severity"));
        Assert.Equal("Request was successfully processed.", Text(detail, "Notification", "Message"));
        Assert.Equal("794600000001", Text(detail, "TrackingNumber"));
        Assert.Equal("12026~794600000001~FDEG", Text(detail, "TrackingNumberUniqueIdentifier"));
        Assert.Equal("FDXE", Text(detail, "CarrierCode"));
        Assert.Equal("FedEx Express", Text(detail, "OperatingCompanyOrCarrierDescription"));
        Assert.Equal("2026-05-02T07:30:00", Text(detail, "ShipTimestamp"));
        Assert.Equal("2", Text(detail, "PackageCount"));
        Assert.Equal("2026-05-04T17:00:00-05:00", Text(detail, "EstimatedDeliveryTimestamp"));
        Assert.Equal("Front desk", Text(detail, "DeliveryLocationDescription"));
        Assert.Equal("1", Text(detail, "DeliveryAttempts"));
        Assert.Equal("J.SMITH", Text(detail, "DeliverySignatureName"));

        var events = detail.Elements("Events").ToList();
        Assert.Equal(2, events.Count);
        Assert.Equal("2026-05-04T10:15:30-05:00", Text(events[0], "Timestamp"));
        Assert.Equal("DL", Text(events[0], "EventType"));
        Assert.Equal("Delivered", Text(events[0], "EventDescription"));
        Assert.Equal("DALLAS", Text(events[0], "Address", "City"));
        Assert.Equal("TX", Text(events[0], "Address", "StateOrProvinceCode"));
        Assert.Equal("75201", Text(events[0], "Address", "PostalCode"));
        Assert.Equal("US", Text(events[0], "Address", "CountryCode"));
        Assert.Equal("DALLAS, TX", Text(events[0], "ArrivalLocation"));
        Assert.Equal("PU", Text(events[1], "EventType"));
        Assert.Null(events[1].Element("StatusExceptionCode"));
        Assert.Null(events[1].Element("Address")!.Element("PostalCode"));
    }

    [Fact]
    public void FedEx_reply_of_an_untrackable_number_is_an_error_notification_without_events()
    {
        var result = TrackingResult.Failed("123", "FedEx", "ERROR", "Tracking number cannot be found.") with { Events = [Delivered] };

        var detail = XElement.Parse(ShipmentTrackingXml.FedEx(7002, result)).Element("CompletedTrackDetails")!.Element("TrackDetails")!;

        Assert.Equal("ERROR", Text(detail, "Notification", "Severity"));
        Assert.Equal("Tracking number cannot be found.", Text(detail, "Notification", "Message"));
        Assert.Equal("123", Text(detail, "TrackingNumber"));
        Assert.Empty(detail.Elements("Events"));
        Assert.Null(detail.Element("ShipTimestamp"));
    }

    [Fact]
    public void FedEx_values_are_cut_to_the_column_widths()
    {
        var result = FedExDelivered with
        {
            CarrierCode = new string('C', 30),
            SignedBy = new string('S', 300),
            Events = [Delivered with { Code = "DLX", StateCode = "TEXAS", PostalCode = "75201-12345", ExceptionCode = new string('E', 40) }],
        };

        var detail = XElement.Parse(ShipmentTrackingXml.FedEx(7001, result)).Element("CompletedTrackDetails")!.Element("TrackDetails")!;
        var e = detail.Element("Events")!;

        Assert.Equal(10, Text(detail, "CarrierCode")!.Length);
        Assert.Equal(200, Text(detail, "DeliverySignatureName")!.Length);
        Assert.Equal("DL", Text(e, "EventType"));
        Assert.Equal("TEX", Text(e, "Address", "StateOrProvinceCode"));
        Assert.Equal("75201-1234", Text(e, "Address", "PostalCode"));
        Assert.Equal(20, Text(e, "StatusExceptionCode")!.Length);
    }

    [Fact]
    public void Ups_response_holds_the_shipment_package_and_activities()
    {
        var result = new TrackingResult("1Z999AA10123456784", "UPS", "Delivered", Delivered.Timestamp, "SMITH", [Delivered, PickedUp])
        {
            InquiryNumber = "1Z999AA10123456784",
            ServiceCode = "003",
            ServiceDescription = "UPS Ground",
            ShipDate = new DateTime(2026, 5, 2),
            PackageCount = 1,
            EstimatedDelivery = new DateTimeOffset(2026, 5, 4, 0, 0, 0, TimeSpan.Zero),
            DeliveryLocation = "Front Door",
        };

        var shipment = XElement.Parse(ShipmentTrackingXml.Ups(result)).Element("Shipment")!;

        Assert.Equal("1Z999AA10123456784", Text(shipment, "InquiryNumber", "Value"));
        Assert.Equal("003", Text(shipment, "Service", "Code"));
        Assert.Equal("UPS Ground", Text(shipment, "Service", "Description"));
        Assert.Equal("20260502", Text(shipment, "PickupDate"));
        Assert.Equal("1", Text(shipment, "NumberOfPackagingUnit"));
        Assert.Equal("20260504", Text(shipment, "DestinationPortDetail", "EstimatedArrival", "Date"));
        var package = shipment.Element("Package")!;
        Assert.Equal("1Z999AA10123456784", Text(package, "TrackingNumber"));

        var activities = package.Elements("Activity").ToList();
        Assert.Equal(2, activities.Count);
        Assert.Equal("DL", Text(activities[0], "Status", "Type"));
        Assert.Equal("Delivered", Text(activities[0], "Status", "Description"));
        Assert.Equal("20260504", Text(activities[0], "Date"));
        Assert.Equal("101530", Text(activities[0], "Time"));
        Assert.Equal("TX", Text(activities[0], "ActivityLocation", "Address", "StateProvinceCode"));
        Assert.Equal("Front Door", Text(activities[0], "ActivityLocation", "Description"));
        Assert.Equal("SMITH", Text(activities[0], "ActivityLocation", "SignedForByName"));
        Assert.Null(activities[1].Element("ActivityLocation")!.Element("Description"));
        Assert.Null(activities[1].Element("ActivityLocation")!.Element("SignedForByName"));
    }

    [Fact]
    public void Ups_response_without_an_estimate_or_inquiry_number_uses_the_tracking_number()
    {
        var result = new TrackingResult("1Z1", "UPS", "In transit", null, null, []);

        var shipment = XElement.Parse(ShipmentTrackingXml.Ups(result)).Element("Shipment")!;

        Assert.Equal("1Z1", Text(shipment, "InquiryNumber", "Value"));
        Assert.Null(shipment.Element("DestinationPortDetail"));
        Assert.Null(shipment.Element("PickupDate"));
        Assert.Empty(shipment.Element("Package")!.Elements("Activity"));
    }

    [Fact]
    public void Ups_error_is_the_primary_error_code_document()
    {
        var result = TrackingResult.Failed("1Z999", "UPS", "151018", "Invalid tracking number " + new string('x', 60));

        var errors = XElement.Parse(ShipmentTrackingXml.Ups(result));

        Assert.Equal("Errors", errors.Name.LocalName);
        Assert.Equal("151018", Text(errors, "ErrorDetail", "PrimaryErrorCode", "Code"));
        Assert.Equal(50, Text(errors, "ErrorDetail", "PrimaryErrorCode", "Description")!.Length);
        Assert.StartsWith("Invalid tracking number", Text(errors, "ErrorDetail", "PrimaryErrorCode", "Description"), StringComparison.Ordinal);
    }

    private static string? Text(XElement element, params string[] path)
    {
        XElement? current = element;
        foreach (var name in path)
        {
            current = current?.Element(name);
        }

        return current?.Value;
    }
}
