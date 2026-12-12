namespace Acuative.InsideEdge.Application.ScrollingReports.Contracts;

/// <summary>
/// One row of the Critical Shipments grids (usp_CriticalShip_GetShipmentToday / usp_CriticalShip_GetLateShipment).
/// Stage is the legacy "Yes"/"No"; Escalated marks a red, bold row (escalation_ind E and not on hold). SiteName is the
/// product ticket's ship_to_name, the field the legacy "Site Name" column showed.
/// </summary>
public sealed record CriticalShipmentDto(
    int TicketNumber,
    int OrderNumber,
    string? OrderType,
    string? Status,
    string Stage,
    string? SiteName,
    string? CityStateCountry,
    string? ShipVia,
    DateTime? EntryDate,
    DateTime? DueDate,
    DateTime? CalculatedShipDate,
    int? DaysLate,
    bool Escalated);

/// <summary>The "Shipments for Today" and "Late Shipments" grids of a warehouse, read at RetrievedAt (server time).</summary>
public sealed record CriticalShipmentsDto(DateTime RetrievedAt, IReadOnlyList<CriticalShipmentDto> Today, IReadOnlyList<CriticalShipmentDto> Late);
