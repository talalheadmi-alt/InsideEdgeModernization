using Acuative.InsideEdge.Application.Utilities.Contracts;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Utilities.Services;

/// <summary>Shipment Tracking (legacy menu "ShipmentTracking", program Acuative.Shipment.TrackService).</summary>
public interface IShipmentTrackingService
{
    Task<Result<IReadOnlyList<ShipmentTrackingRowDto>>> SearchAsync(ShipmentTrackingSearch search, CancellationToken ct = default);

    /// <summary>The legacy Update Tracking: tracks the selected trackable rows with the carrier and saves the replies.</summary>
    Task<Result<UpdateTrackingResult>> UpdateTrackingAsync(UpdateTrackingRequest request, CancellationToken ct = default);

    /// <summary>The legacy automatic mode (@isAuto 'Y'): every trackable airbill of the carrier shipped in the last days.</summary>
    Task<AutomaticTrackingSummary> RunAutomaticAsync(string carrier, CancellationToken ct = default);
}
