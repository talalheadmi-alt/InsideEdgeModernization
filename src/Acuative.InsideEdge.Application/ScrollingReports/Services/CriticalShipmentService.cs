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
/// Critical Shipments (legacy ScrollingReport\CriticalShipments). Retrieve lists the open product tickets of a
/// warehouse that must ship today ("Shipments for Today") and those whose calculated ship date has passed ("Late
/// Shipments"), in the procedures' order. Stage? is Yes or No; an escalated ticket not on hold is shown red and bold.
/// </summary>
public sealed class CriticalShipmentService(
    ICriticalShipmentQueries queries,
    IWarehouseQueries warehouses,
    IPermissionService permissions,
    ICurrentUser currentUser,
    IOptions<ScrollingReportOptions> options,
    TimeProvider timeProvider) : ICriticalShipmentService
{
    public Task<ScrollingReportOptionsDto> GetOptionsAsync(CancellationToken ct = default) =>
        ScrollingReportRules.OptionsAsync(
            warehouses,
            permissions,
            currentUser,
            LegacyMenus.CriticalShipments,
            LegacyMenus.CriticalShipmentsRefreshOperation,
            ScrollingReportRules.RefreshSeconds(options.Value.CriticalShipmentsRefreshSeconds),
            ct);

    public async Task<Result<CriticalShipmentsDto>> GetAsync(int? warehouseId, CancellationToken ct = default)
    {
        var errors = new FieldErrors();
        var warehouse = ScrollingReportRules.Warehouse(warehouseId, errors);
        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        var today = await queries.GetTodayAsync(warehouse!.Value, ct);
        var late = await queries.GetLateAsync(warehouse.Value, ct);
        return new CriticalShipmentsDto(timeProvider.GetLocalNow().DateTime, [.. today.Select(ToDto)], [.. late.Select(ToDto)]);
    }

    internal static CriticalShipmentDto ToDto(CriticalShipmentRow row) =>
        new(
            row.OpsTicketNumber,
            row.OrderNumber,
            row.OrderType,
            row.StatusDescription,
            ScrollingReportRules.YesNo(row.StagingIndicator),
            row.ShipToName,
            row.CityState,
            row.ShipDescription,
            row.EnteredDate,
            row.DueDate,
            row.CalculatedDate,
            row.DaysLate,
            ScrollingReportRules.Is(row.EscalationIndicator, "E") && !ScrollingReportRules.Is(row.HoldIndicator, "Y"));
}
