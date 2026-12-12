namespace Acuative.InsideEdge.Application.ScrollingReports.Persistence;

/// <summary>A row of usp_CriticalShip_GetShipmentToday / usp_CriticalShip_GetLateShipment as the procedure returns it.</summary>
public sealed record CriticalShipmentRow(
    int OpsTicketNumber,
    int OrderNumber,
    string? OrderType,
    string? StatusDescription,
    string? StagingIndicator,
    string? ShipToName,
    string? CityState,
    string? ShipDescription,
    DateTime? EnteredDate,
    DateTime? DueDate,
    DateTime? CalculatedDate,
    int? DaysLate,
    string? EscalationIndicator,
    string? HoldIndicator);

/// <summary>Reads of the Critical Shipments screen (legacy TicketComponent GetTodayShipments / GetLateShipments).</summary>
public interface ICriticalShipmentQueries
{
    /// <summary>usp_CriticalShip_GetShipmentToday: open product tickets of the warehouse whose calculated ship date is today.</summary>
    Task<IReadOnlyList<CriticalShipmentRow>> GetTodayAsync(int warehouseId, CancellationToken ct = default);

    /// <summary>usp_CriticalShip_GetLateShipment: open product tickets of the warehouse whose calculated ship date has passed.</summary>
    Task<IReadOnlyList<CriticalShipmentRow>> GetLateAsync(int warehouseId, CancellationToken ct = default);
}
