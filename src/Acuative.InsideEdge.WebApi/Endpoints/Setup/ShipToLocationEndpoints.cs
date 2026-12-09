using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Application.Setup.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Acuative.InsideEdge.WebApi.Models;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup;

internal sealed class ShipToLocationEndpoints : IEndpointGroup
{
    private const string GetName = "GetShipToLocation";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/ship-to-locations")
            .WithTags("Ship To Locations")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetShipToLocationList")
            .WithSummary("List Ship To Locations (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.ShipToLocation, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{shipToLocationCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Ship To Locations record.")
            .RequirePermission(LegacyMenus.ShipToLocation, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateShipToLocation")
            .WithSummary("Create a Ship To Locations record.")
            .RequirePermission(LegacyMenus.ShipToLocation, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{shipToLocationCd}", UpdateAsync)
            .WithName("UpdateShipToLocation")
            .WithSummary("Update a Ship To Locations record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.ShipToLocation, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{shipToLocationCd}", DeleteAsync)
            .WithName("DeleteShipToLocation")
            .WithSummary("Deactivate a Ship To Locations record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.ShipToLocation, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<ShipToLocationDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IShipToLocationService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<ShipToLocationDto>, ProblemHttpResult>> GetAsync(
        string shipToLocationCd, IShipToLocationService service, CancellationToken ct) =>
        (await service.GetAsync([shipToLocationCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<ShipToLocationDto>, ProblemHttpResult>> CreateAsync(
        CreateShipToLocationRequest request, IShipToLocationService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { shipToLocationCd = dto.ShipToLocationCd });

    private static async Task<Results<Ok<ShipToLocationDto>, ProblemHttpResult>> UpdateAsync(
        string shipToLocationCd, UpdateShipToLocationRequest request, IShipToLocationService service, CancellationToken ct) =>
        (await service.UpdateAsync([shipToLocationCd], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        string shipToLocationCd, [FromHeader(Name = "If-Match")] string? ifMatch, IShipToLocationService service, CancellationToken ct) =>
        (await service.DeleteAsync([shipToLocationCd], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
