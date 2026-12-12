using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.ScrollingReports.Contracts;
using Acuative.InsideEdge.Application.ScrollingReports.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.ScrollingReports;

/// <summary>Released Product Tickets (legacy menu "Released Product Tickets").</summary>
internal sealed class ReleasedProductTicketEndpoints : IEndpointGroup
{
    private const string Menu = LegacyMenus.ReleasedProductTickets;

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/scrolling-reports/released-product-tickets")
            .WithTags("Scrolling Reports")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("options", GetOptionsAsync)
            .WithName("GetReleasedProductTicketOptions")
            .WithSummary("The warehouses, the refresh interval and whether the user may stop the refresh (operation tchkRefreshReleased).")
            .RequirePermission(Menu, PermissionLevel.View);

        group.MapGet(string.Empty, GetAsync)
            .WithName("GetReleasedProductTickets")
            .WithSummary("Released and picked product tickets of the warehouse (usp_ReleasedProdtTkt_Get_ReleasedProdtTktDetails). ?warehouseId=")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("after-5pm", GetAfter5PmReportAsync)
            .WithName("GetReleasedProductTicketsAfter5PmReport")
            .WithSummary("The 5:00 PM report: tickets released but not yet shipped, with their products. ?warehouseId=")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapPost("picking-tickets", PrintPickingTicketsAsync)
            .WithName("PrintPickingTickets")
            .WithSummary("Set every released ticket of the warehouse to Picked and return their picking tickets (empty when none is released). 409 when a ticket was changed meanwhile.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("picking-tickets/{ticketNumber:int}", ReprintAsync)
            .WithName("ReprintPickingTicket")
            .WithSummary("The picking ticket of one ticket with its current status, unchanged (empty when not found). ?warehouseId=")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem();
    }

    private static async Task<Ok<ScrollingReportOptionsDto>> GetOptionsAsync(IReleasedProductTicketService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetOptionsAsync(ct));

    private static async Task<Results<Ok<ScrollingReportRows<ReleasedProductTicketDto>>, ProblemHttpResult>> GetAsync(
        int? warehouseId, IReleasedProductTicketService service, CancellationToken ct) =>
        (await service.GetAsync(warehouseId, ct)).ToOk();

    private static async Task<Results<Ok<IReadOnlyList<After5PmTicketDto>>, ProblemHttpResult>> GetAfter5PmReportAsync(
        int? warehouseId, IReleasedProductTicketService service, CancellationToken ct) =>
        (await service.GetAfter5PmReportAsync(warehouseId, ct)).ToOk();

    private static async Task<Results<Ok<IReadOnlyList<PickingTicketDto>>, ProblemHttpResult>> PrintPickingTicketsAsync(
        PrintPickingTicketsRequest request, IReleasedProductTicketService service, CancellationToken ct) =>
        (await service.PrintPickingTicketsAsync(request, ct)).ToOk();

    private static async Task<Results<Ok<IReadOnlyList<PickingTicketDto>>, ProblemHttpResult>> ReprintAsync(
        int ticketNumber, int? warehouseId, IReleasedProductTicketService service, CancellationToken ct) =>
        (await service.ReprintAsync(warehouseId, ticketNumber, ct)).ToOk();
}
