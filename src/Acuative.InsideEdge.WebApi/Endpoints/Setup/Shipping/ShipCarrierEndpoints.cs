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

internal sealed class ShipCarrierEndpoints : IEndpointGroup
{
    private const string GetName = "GetShipCarrier";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/shipping-carriers")
            .WithTags("Shipping Carriers")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetShipCarrierList")
            .WithSummary("List Shipping Carriers (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.ShipCarrier, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{carrierCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Shipping Carriers record.")
            .RequirePermission(LegacyMenus.ShipCarrier, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateShipCarrier")
            .WithSummary("Create a Shipping Carriers record.")
            .RequirePermission(LegacyMenus.ShipCarrier, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{carrierCd}", UpdateAsync)
            .WithName("UpdateShipCarrier")
            .WithSummary("Update a Shipping Carriers record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.ShipCarrier, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<ShipCarrierDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IShipCarrierService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<ShipCarrierDto>, ProblemHttpResult>> GetAsync(
        string carrierCd, IShipCarrierService service, CancellationToken ct) =>
        (await service.GetAsync([carrierCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<ShipCarrierDto>, ProblemHttpResult>> CreateAsync(
        CreateShipCarrierRequest request, IShipCarrierService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { carrierCd = dto.CarrierCd });

    private static async Task<Results<Ok<ShipCarrierDto>, ProblemHttpResult>> UpdateAsync(
        string carrierCd, UpdateShipCarrierRequest request, IShipCarrierService service, CancellationToken ct) =>
        (await service.UpdateAsync([carrierCd], request, ct)).ToOk();
}
