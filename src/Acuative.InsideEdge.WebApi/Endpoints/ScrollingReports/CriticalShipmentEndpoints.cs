using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.ScrollingReports.Contracts;
using Acuative.InsideEdge.Application.ScrollingReports.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.ScrollingReports;

/// <summary>Critical Shipments (legacy menu "CriticalShipments").</summary>
internal sealed class CriticalShipmentEndpoints : IEndpointGroup
{
    private const string Menu = LegacyMenus.CriticalShipments;

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/scrolling-reports/critical-shipments")
            .WithTags("Scrolling Reports")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("options", GetOptionsAsync)
            .WithName("GetCriticalShipmentOptions")
            .WithSummary("The warehouses, the refresh interval and whether the user may stop the refresh (operation tchkRefreshCritical).")
            .RequirePermission(Menu, PermissionLevel.View);

        group.MapGet(string.Empty, GetAsync)
            .WithName("GetCriticalShipments")
            .WithSummary("Shipments for today and late shipments of the warehouse (usp_CriticalShip_GetShipmentToday / usp_CriticalShip_GetLateShipment). ?warehouseId=")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();
    }

    private static async Task<Ok<ScrollingReportOptionsDto>> GetOptionsAsync(ICriticalShipmentService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetOptionsAsync(ct));

    private static async Task<Results<Ok<CriticalShipmentsDto>, ProblemHttpResult>> GetAsync(
        int? warehouseId, ICriticalShipmentService service, CancellationToken ct) =>
        (await service.GetAsync(warehouseId, ct)).ToOk();
}
