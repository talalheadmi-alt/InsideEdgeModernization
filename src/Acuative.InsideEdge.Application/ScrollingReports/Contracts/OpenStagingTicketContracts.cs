namespace Acuative.InsideEdge.Application.ScrollingReports.Contracts;

/// <summary>
/// One row of the Open Staging Tickets grid (usp_OpenStagingTickets_Get_Data): a staging labor ticket and its product
/// ticket. Hold is "Y", "N" or blank. Overdue (product due today or earlier) shows the row in blue; Escalated in red.
/// </summary>
public sealed record OpenStagingTicketDto(
    int OrderNumber,
    int? ProductTicketNumber,
    DateTime? ProductDueDate,
    string Hold,
    string? ProductStatus,
    DateTime? TestRoomDate,
    int LaborTicketNumber,
    string? Office,
    string? Service,
    string? ClientContract,
    string? SiteName,
    string? CityStateCountry,
    string? ScheduledTo,
    DateTime? ScheduledDate,
    bool Overdue,
    bool Escalated);
