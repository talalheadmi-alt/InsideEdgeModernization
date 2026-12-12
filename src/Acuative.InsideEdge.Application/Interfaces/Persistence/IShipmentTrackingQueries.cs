using Acuative.InsideEdge.Application.Interfaces.Integrations;
using Acuative.InsideEdge.Application.Utilities.Contracts;

namespace Acuative.InsideEdge.Application.Interfaces.Persistence;

/// <summary>Read-only queries of the Shipment Tracking screen (legacy Acuative.Shipment.TrackService).</summary>
public interface IShipmentTrackingQueries
{
    /// <summary>
    /// usp_track_get_ticket_airbills: interactive mode lists every airbill, automatic mode (@isAuto 'Y') only the trackable
    /// ones. An empty carrier with a ticket number lists that ticket whatever the carrier.
    /// </summary>
    Task<IReadOnlyList<ShipmentTrackingRowDto>> SearchAsync(
        string carrierCode, DateTime fromDate, DateTime toDate, int ticketNumber, int clientId, string contractCode, bool automatic, CancellationToken ct = default);
}

/// <summary>Writes of the Shipment Tracking screen: usp_track_insert (FedEx) and usp_track_insert_ups (UPS).</summary>
public interface IShipmentTrackingStore
{
    /// <summary>
    /// Saves a carrier reply in the XML shape the procedure reads. Returns the procedure's @error_message (null when none).
    /// </summary>
    Task<string?> SaveTrackingAsync(string carrierCode, int ticketNumber, string trackingNumber, TrackingResult result, int userId, CancellationToken ct = default);
}
