using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Shipping.Contracts;
using Acuative.InsideEdge.Application.Setup.Shipping.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Acuative.InsideEdge.WebApi.Models;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Shipping;

internal sealed class ShipMethodEndpoints : IEndpointGroup
{
    private const string GetName = "GetShipMethod";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/shipping-methods")
            .WithTags("Shipping Methods")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetShipMethodList")
            .WithSummary("List Shipping Methods (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.ShipMethod, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{shipCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Shipping Methods record.")
            .RequirePermission(LegacyMenus.ShipMethod, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateShipMethod")
            .WithSummary("Create a Shipping Methods record.")
            .RequirePermission(LegacyMenus.ShipMethod, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{shipCd}", UpdateAsync)
            .WithName("UpdateShipMethod")
            .WithSummary("Update a Shipping Methods record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.ShipMethod, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<ShipMethodDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IShipMethodService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<ShipMethodDto>, ProblemHttpResult>> GetAsync(
        string shipCd, IShipMethodService service, CancellationToken ct) =>
        (await service.GetAsync([shipCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<ShipMethodDto>, ProblemHttpResult>> CreateAsync(
        CreateShipMethodRequest request, IShipMethodService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { shipCd = dto.ShipCd });

    private static async Task<Results<Ok<ShipMethodDto>, ProblemHttpResult>> UpdateAsync(
        string shipCd, UpdateShipMethodRequest request, IShipMethodService service, CancellationToken ct) =>
        (await service.UpdateAsync([shipCd], request, ct)).ToOk();
}
