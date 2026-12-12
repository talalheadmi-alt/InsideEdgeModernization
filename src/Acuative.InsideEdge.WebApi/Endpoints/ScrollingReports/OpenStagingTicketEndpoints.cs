using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.ScrollingReports.Contracts;
using Acuative.InsideEdge.Application.ScrollingReports.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.ScrollingReports;

/// <summary>Open Staging Tickets (legacy menu "Staging Tickets").</summary>
internal sealed class OpenStagingTicketEndpoints : IEndpointGroup
{
    private const string Menu = LegacyMenus.OpenStagingTickets;

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/scrolling-reports/open-staging-tickets")
            .WithTags("Scrolling Reports")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("options", GetOptionsAsync)
            .WithName("GetOpenStagingTicketOptions")
            .WithSummary("The warehouses, the refresh interval and whether the user may stop the refresh (operation tchkRefreshStaging).")
            .RequirePermission(Menu, PermissionLevel.View);

        group.MapGet(string.Empty, GetAsync)
            .WithName("GetOpenStagingTickets")
            .WithSummary("Open staging labor tickets of the warehouse's offices (usp_OpenStagingTickets_Get_Data). ?warehouseId=")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();
    }

    private static async Task<Ok<ScrollingReportOptionsDto>> GetOptionsAsync(IOpenStagingTicketService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetOptionsAsync(ct));

    private static async Task<Results<Ok<ScrollingReportRows<OpenStagingTicketDto>>, ProblemHttpResult>> GetAsync(
        int? warehouseId, IOpenStagingTicketService service, CancellationToken ct) =>
        (await service.GetAsync(warehouseId, ct)).ToOk();
}
