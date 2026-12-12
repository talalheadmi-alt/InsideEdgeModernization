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

internal sealed class ShipViaEndpoints : IEndpointGroup
{
    private const string GetName = "GetShipVia";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/ship-via")
            .WithTags("Ship Via")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetShipViaList")
            .WithSummary("List Ship Via (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.ShipVia, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{contractCd}/{clientId:int}/{carrierCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Ship Via record.")
            .RequirePermission(LegacyMenus.ShipVia, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateShipVia")
            .WithSummary("Create a Ship Via record.")
            .RequirePermission(LegacyMenus.ShipVia, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<ShipViaDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IShipViaService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<ShipViaDto>, ProblemHttpResult>> GetAsync(
        string contractCd, int clientId, string carrierCd, IShipViaService service, CancellationToken ct) =>
        (await service.GetAsync([contractCd, clientId, carrierCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<ShipViaDto>, ProblemHttpResult>> CreateAsync(
        CreateShipViaRequest request, IShipViaService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { contractCd = dto.ContractCd, clientId = dto.ClientId, carrierCd = dto.CarrierCd });
}
