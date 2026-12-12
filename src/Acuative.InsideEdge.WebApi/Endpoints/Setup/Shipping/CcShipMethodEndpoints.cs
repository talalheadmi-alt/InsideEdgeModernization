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

/// <summary>
/// Client shipping markups (legacy menu "Client Shipping Methods", table cc_ship_method). One row is
/// /{clientId}/{shipCd}/{contractCd?}: leave the contract out for the markup of every contract. No DELETE (legacy had none).
/// </summary>
internal sealed class CcShipMethodEndpoints : IEndpointGroup
{
    private const string GetName = "GetCcShipMethod";
    private const string Menu = LegacyMenus.CcShipMethod;

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/client-shipping-markup")
            .WithTags("Client Shipping Markup")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetCcShipMethodList")
            .WithSummary("List client shipping markups (paged; search, sort and filter by field, for example ?clientId=19).")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{clientId:int}/{shipCd}/{contractCd?}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one client shipping markup.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateCcShipMethod")
            .WithSummary("Create a client shipping markup. Client, contract and shipping code must be a new combination.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{clientId:int}/{shipCd}/{contractCd?}", UpdateAsync)
            .WithName("UpdateCcShipMethod")
            .WithSummary("Change the markup. Send the rowVersion you read; the key fields cannot change.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        var lookups = group.MapGroup("lookups");
        lookups.MapGet("clients", GetClientsAsync)
            .WithName("GetCcShipMethodClientOptions")
            .WithSummary("Active clients, ordered by id.")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("contracts", GetContractsAsync)
            .WithName("GetCcShipMethodContractOptions")
            .WithSummary("Contracts of active clients, optionally of one client (?clientId=19).")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("ship-methods", GetShipMethodsAsync)
            .WithName("GetCcShipMethodShipMethodOptions")
            .WithSummary("Shipping methods (code, description, carrier).")
            .RequirePermission(Menu, PermissionLevel.View);
    }

    private static async Task<Results<Ok<PagedResult<CcShipMethodDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, ICcShipMethodService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<CcShipMethodDto>, ProblemHttpResult>> GetAsync(
        int clientId, string shipCd, string? contractCd, ICcShipMethodService service, CancellationToken ct) =>
        (await service.GetAsync([clientId, contractCd ?? string.Empty, shipCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<CcShipMethodDto>, ProblemHttpResult>> CreateAsync(
        CreateCcShipMethodRequest request, ICcShipMethodService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { clientId = dto.ClientId, shipCd = dto.ShipCd, contractCd = dto.ContractCd });

    private static async Task<Results<Ok<CcShipMethodDto>, ProblemHttpResult>> UpdateAsync(
        int clientId, string shipCd, string? contractCd, UpdateCcShipMethodRequest request, ICcShipMethodService service, CancellationToken ct) =>
        (await service.UpdateAsync([clientId, contractCd ?? string.Empty, shipCd], request, ct)).ToOk();

    private static async Task<Ok<IReadOnlyList<ShipMarkupClientOption>>> GetClientsAsync(ICcShipMethodService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetClientsAsync(ct));

    private static async Task<Ok<IReadOnlyList<ShipMarkupContractOption>>> GetContractsAsync(
        int? clientId, ICcShipMethodService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetContractsAsync(clientId, ct));

    private static async Task<Ok<IReadOnlyList<ShipMarkupMethodOption>>> GetShipMethodsAsync(ICcShipMethodService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetShipMethodsAsync(ct));
}
