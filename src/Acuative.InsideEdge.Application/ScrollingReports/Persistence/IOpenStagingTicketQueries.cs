namespace Acuative.InsideEdge.Application.ScrollingReports.Persistence;

/// <summary>
/// A row of usp_OpenStagingTickets_Get_Data as the procedure returns it. The dates are CONVERT(..., 101) text
/// ("MM/dd/yyyy").
/// </summary>
public sealed record OpenStagingTicketRow(
    int OrderNumber,
    int? OpsTicketNumber,
    string? ProductDueDate,
    string? HoldIndicator,
    string? StatusDescription,
    string? StagingDate,
    int OlsTicketNumber,
    string? OfficeCode,
    string? ServiceTypeDescription,
    string? ClientContract,
    string? SiteName,
    string? SiteDetails,
    string? ScheduledTo,
    string? ScheduledDate,
    string? EscalationIndicator);

/// <summary>Read of the Open Staging Tickets screen (legacy TicketComponent GetOpenStagingTicketDetails).</summary>
public interface IOpenStagingTicketQueries
{
    /// <summary>usp_OpenStagingTickets_Get_Data: the open staging labor tickets of the warehouse's offices.</summary>
    Task<IReadOnlyList<OpenStagingTicketRow>> GetTicketsAsync(int warehouseId, CancellationToken ct = default);
}
