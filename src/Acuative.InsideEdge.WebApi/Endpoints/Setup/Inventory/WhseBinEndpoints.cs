using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Application.Setup.Inventory.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Acuative.InsideEdge.WebApi.Models;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Inventory;

/// <summary>
/// Warehouse bin locations. No DELETE (legacy parity: users untick Active). Hand-maintained: keep it when re-running
/// </summary>
internal sealed class WhseBinEndpoints : IEndpointGroup
{
    private const string GetName = "GetWhseBin";
    private const string KeyRoute = "{whseId:int}/{rack}/{upright:int:range(0,255)}/{shelf}";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/warehouse-bins")
            .WithTags("Warehouse Bin Locations")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetWhseBinList")
            .WithSummary("List Warehouse Bin Locations (paged; search, sort and filter by field, e.g. ?whseId=1&rack=A).")
            .RequirePermission(LegacyMenus.WhseBin, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet(KeyRoute, GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Warehouse Bin Locations record.")
            .RequirePermission(LegacyMenus.WhseBin, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateWhseBin")
            .WithSummary("Create a Warehouse Bin Locations record (the warehouse must be an active parent warehouse and the rack/upright/shelf a bin).")
            .RequirePermission(LegacyMenus.WhseBin, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut(KeyRoute, UpdateAsync)
            .WithName("UpdateWhseBin")
            .WithSummary("Update a Warehouse Bin Locations record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.WhseBin, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        var lookups = group.MapGroup("lookups");

        lookups.MapGet("warehouses", GetWarehousesAsync)
            .WithName("GetWhseBinWarehouses")
            .WithSummary("Warehouses a bin can belong to: active, no employee, no parent; ordered by id.")
            .RequirePermission(LegacyMenus.WhseBin, PermissionLevel.View);

        lookups.MapGet("racks", GetRacksAsync)
            .WithName("GetWhseBinRacks")
            .WithSummary("Distinct racks of the bin table, ascending.")
            .RequirePermission(LegacyMenus.WhseBin, PermissionLevel.View);

        lookups.MapGet("uprights", GetUprightsAsync)
            .WithName("GetWhseBinUprights")
            .WithSummary("Distinct uprights of the bin table, ascending.")
            .RequirePermission(LegacyMenus.WhseBin, PermissionLevel.View);

        lookups.MapGet("shelves", GetShelvesAsync)
            .WithName("GetWhseBinShelves")
            .WithSummary("Distinct shelves of the bin table, ascending.")
            .RequirePermission(LegacyMenus.WhseBin, PermissionLevel.View);

        lookups.MapGet("bin-locations", GetBinLocationsAsync)
            .WithName("GetWhseBinLocations")
            .WithSummary("Valid (rack, upright, shelf) rows of the bin table; optional rack and upright filters.")
            .RequirePermission(LegacyMenus.WhseBin, PermissionLevel.View);
    }

    private static async Task<Results<Ok<PagedResult<WhseBinDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IWhseBinService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<WhseBinDto>, ProblemHttpResult>> GetAsync(
        int whseId, string rack, byte upright, string shelf, IWhseBinService service, CancellationToken ct) =>
        (await service.GetAsync([whseId, rack, upright, shelf], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<WhseBinDto>, ProblemHttpResult>> CreateAsync(
        CreateWhseBinRequest request, IWhseBinService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { whseId = dto.WhseId, rack = dto.Rack, upright = dto.Upright, shelf = dto.Shelf });

    private static async Task<Results<Ok<WhseBinDto>, ProblemHttpResult>> UpdateAsync(
        int whseId, string rack, byte upright, string shelf, UpdateWhseBinRequest request, IWhseBinService service, CancellationToken ct) =>
        (await service.UpdateAsync([whseId, rack, upright, shelf], request, ct)).ToOk();

    private static async Task<Ok<IReadOnlyList<ParentWarehouseOption>>> GetWarehousesAsync(IWhseBinService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetWarehousesAsync(ct));

    private static async Task<Ok<IReadOnlyList<string>>> GetRacksAsync(IWhseBinService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetRacksAsync(ct));

    private static async Task<Ok<IReadOnlyList<byte>>> GetUprightsAsync(IWhseBinService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetUprightsAsync(ct));

    private static async Task<Ok<IReadOnlyList<string>>> GetShelvesAsync(IWhseBinService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetShelvesAsync(ct));

    private static async Task<Ok<IReadOnlyList<BinLocationOption>>> GetBinLocationsAsync(
        string? rack, byte? upright, IWhseBinService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetBinLocationsAsync(rack, upright, ct));
}
