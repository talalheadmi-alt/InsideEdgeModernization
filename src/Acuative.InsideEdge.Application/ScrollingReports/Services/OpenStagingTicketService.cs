using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.ScrollingReports.Contracts;
using Acuative.InsideEdge.Application.ScrollingReports.Persistence;
using Acuative.InsideEdge.Application.Setup.Inventory.Persistence;
using Acuative.InsideEdge.SharedKernel.Results;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.Application.ScrollingReports.Services;

/// <summary>
/// Open Staging Tickets (legacy ScrollingReport\OpenStagingTickets, form StagingTickets). Retrieve lists the open
/// staging labor tickets (STA, not closed, cancelled or on hold) of the offices of a warehouse with their product
/// ticket. Prod Ticket # 0 is blank, Hold? is Y, N or blank; a product due today or earlier shows the row in blue and an
/// escalated product ticket in red.
/// </summary>
public sealed class OpenStagingTicketService(
    IOpenStagingTicketQueries queries,
    IWarehouseQueries warehouses,
    IPermissionService permissions,
    ICurrentUser currentUser,
    IOptions<ScrollingReportOptions> options,
    TimeProvider timeProvider) : IOpenStagingTicketService
{
    public Task<ScrollingReportOptionsDto> GetOptionsAsync(CancellationToken ct = default) =>
        ScrollingReportRules.OptionsAsync(
            warehouses,
            permissions,
            currentUser,
            LegacyMenus.OpenStagingTickets,
            LegacyMenus.OpenStagingTicketsRefreshOperation,
            ScrollingReportRules.RefreshSeconds(options.Value.OpenStagingTicketsRefreshSeconds),
            ct);

    public async Task<Result<ScrollingReportRows<OpenStagingTicketDto>>> GetAsync(int? warehouseId, CancellationToken ct = default)
    {
        var errors = new FieldErrors();
        var warehouse = ScrollingReportRules.Warehouse(warehouseId, errors);
        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        var now = timeProvider.GetLocalNow().DateTime;
        var rows = await queries.GetTicketsAsync(warehouse!.Value, ct);
        return new ScrollingReportRows<OpenStagingTicketDto>(now, [.. rows.Select(row => ToDto(row, now.Date))]);
    }

    internal static OpenStagingTicketDto ToDto(OpenStagingTicketRow row, DateTime today)
    {
        var dueDate = ScrollingReportRules.LegacyDate(row.ProductDueDate);
        return new(
            row.OrderNumber,
            row.OpsTicketNumber is > 0 ? row.OpsTicketNumber : null,
            dueDate,
            Hold(row.HoldIndicator),
            row.StatusDescription,
            ScrollingReportRules.LegacyDate(row.StagingDate),
            row.OlsTicketNumber,
            row.OfficeCode,
            row.ServiceTypeDescription,
            row.ClientContract,
            row.SiteName,
            row.SiteDetails,
            row.ScheduledTo,
            ScrollingReportRules.LegacyDate(row.ScheduledDate),
            dueDate is { } due && due <= today,
            ScrollingReportRules.Is(row.EscalationIndicator, "E"));
    }

    /// <summary>Legacy GetRecords: a true indicator is "Y", a false one "N", no indicator blank.</summary>
    private static string Hold(string? indicator) => indicator?.Trim() switch
    {
        null or "" => string.Empty,
        "Y" => "Y",
        _ => "N",
    };
}
