using System.Text.Json;

namespace Acuative.InsideEdge.Integrations.Ups;

// The parts of the UPS Tracking API reply (GET /api/track/v1/details/{inquiryNumber}) the legacy usp_track_insert_ups stores.

internal sealed record UpsTrackReply(UpsTrackResponse? TrackResponse, UpsErrorResponse? Response);

internal sealed record UpsErrorResponse(IReadOnlyList<UpsMessage>? Errors);

internal sealed record UpsMessage(string? Code, string? Message);

internal sealed record UpsTrackResponse(IReadOnlyList<UpsShipment>? Shipment);

internal sealed record UpsShipment(string? InquiryNumber, string? PickupDate, IReadOnlyList<UpsPackage>? Package, IReadOnlyList<UpsMessage>? Warnings);

internal sealed record UpsPackage(
    string? TrackingNumber,
    IReadOnlyList<UpsDeliveryDate>? DeliveryDate,
    UpsDeliveryTime? DeliveryTime,
    IReadOnlyList<UpsActivity>? Activity,
    UpsStatus? CurrentStatus,
    JsonElement? PackageCount,
    UpsService? Service,
    UpsDeliveryInformation? DeliveryInformation);

internal sealed record UpsDeliveryDate(string? Type, string? Date);

internal sealed record UpsDeliveryTime(string? Type, string? StartTime, string? EndTime);

internal sealed record UpsActivity(UpsActivityLocation? Location, UpsStatus? Status, string? Date, string? Time);

internal sealed record UpsActivityLocation(UpsAddress? Address);

internal sealed record UpsAddress(string? City, string? StateProvince, string? PostalCode, string? CountryCode, string? Country);

internal sealed record UpsStatus(string? Type, string? Description, string? Code);

internal sealed record UpsService(string? Code, string? Description);

internal sealed record UpsDeliveryInformation(string? ReceivedBy, string? Location);
