using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Utilities.Contracts;
using Acuative.InsideEdge.Application.Utilities.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Utilities;

/// <summary>Shipment Tracking (legacy menu "ShipmentTracking").</summary>
internal sealed class ShipmentTrackingEndpoints : IEndpointGroup
{
    private const string Menu = LegacyMenus.UtilityShipmentTracking;

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/utilities/shipment-tracking")
            .WithTags("Utilities")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet(string.Empty, SearchAsync)
            .WithName("SearchShipmentTracking")
            .WithSummary("Shipped product tickets (usp_track_get_ticket_airbills). ?carrier=FED|UPS&fromDate=&toDate=&ticketNumber=&clientId=&contractCode=")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapPost("update", UpdateAsync)
            .WithName("UpdateShipmentTracking")
            .WithSummary("Track the selected trackable airbills with FedEx or UPS, save the replies and return the reloaded grid. 503 when the carrier integration is not configured.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
    }

    private static async Task<Results<Ok<IReadOnlyList<ShipmentTrackingRowDto>>, ProblemHttpResult>> SearchAsync(
        string? carrier, DateTime? fromDate, DateTime? toDate, int? ticketNumber, int? clientId, string? contractCode,
        IShipmentTrackingService service, CancellationToken ct) =>
        (await service.SearchAsync(new ShipmentTrackingSearch(carrier, fromDate, toDate, ticketNumber, clientId, contractCode), ct)).ToOk();

    private static async Task<Results<Ok<UpdateTrackingResult>, ProblemHttpResult>> UpdateAsync(
        UpdateTrackingRequest request, IShipmentTrackingService service, CancellationToken ct) =>
        (await service.UpdateTrackingAsync(request, ct)).ToOk();
}
