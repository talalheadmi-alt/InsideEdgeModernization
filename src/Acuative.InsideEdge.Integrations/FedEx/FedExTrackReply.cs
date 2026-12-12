using System.Text.Json;

namespace Acuative.InsideEdge.Integrations.FedEx;

// The parts of the FedEx Track API reply (POST /track/v1/trackingnumbers) the legacy usp_track_insert stores.

internal sealed record FedExTrackReply(FedExTrackOutput? Output, IReadOnlyList<FedExError>? Errors);

internal sealed record FedExTrackOutput(IReadOnlyList<FedExCompleteTrackResult>? CompleteTrackResults);

internal sealed record FedExCompleteTrackResult(string? TrackingNumber, IReadOnlyList<FedExTrackResult>? TrackResults);

internal sealed record FedExTrackResult(
    FedExTrackingNumberInfo? TrackingNumberInfo,
    FedExStatusDetail? LatestStatusDetail,
    IReadOnlyList<FedExDateAndTime>? DateAndTimes,
    FedExPackageDetails? PackageDetails,
    FedExServiceDetail? ServiceDetail,
    FedExDeliveryDetails? DeliveryDetails,
    IReadOnlyList<FedExScanEvent>? ScanEvents,
    FedExDeliveryWindow? EstimatedDeliveryTimeWindow,
    FedExError? Error);

internal sealed record FedExTrackingNumberInfo(string? TrackingNumber, string? TrackingNumberUniqueId, string? CarrierCode);

internal sealed record FedExStatusDetail(string? Code, string? StatusByLocale, string? Description);

internal sealed record FedExDateAndTime(string? Type, string? DateTime);

internal sealed record FedExPackageDetails(JsonElement? Count);

internal sealed record FedExServiceDetail(string? Type, string? Description);

internal sealed record FedExDeliveryDetails(string? ReceivedByName, string? LocationDescription, JsonElement? DeliveryAttempts);

internal sealed record FedExScanEvent(
    string? Date,
    string? EventType,
    string? EventDescription,
    string? ExceptionCode,
    string? ExceptionDescription,
    FedExLocation? ScanLocation,
    string? LocationType);

internal sealed record FedExLocation(string? City, string? StateOrProvinceCode, string? PostalCode, string? CountryCode);

internal sealed record FedExDeliveryWindow(FedExWindow? Window);

internal sealed record FedExWindow(string? Begins, string? Ends);

internal sealed record FedExError(string? Code, string? Message);
