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

/// <summary>Warehouses (legacy menu "Warehouse"). Hand-written; no DELETE (deactivate with activeInd = N).</summary>
internal sealed class WarehouseEndpoints : IEndpointGroup
{
    private const string GetName = "GetWarehouse";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/warehouses")
            .WithTags("Warehouses")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetWarehouseList")
            .WithSummary("List Warehouses (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.Warehouse, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{whseId:int}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one warehouse.")
            .RequirePermission(LegacyMenus.Warehouse, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateWarehouse")
            .WithSummary("Create a warehouse (the id is generated).")
            .RequirePermission(LegacyMenus.Warehouse, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{whseId:int}", UpdateAsync)
            .WithName("UpdateWarehouse")
            .WithSummary("Update a warehouse. Send the rowVersion you read.")
            .RequirePermission(LegacyMenus.Warehouse, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("{whseId:int}/sub-warehouses", GetSubWarehousesAsync)
            .WithName("GetSubWarehouses")
            .WithSummary("Sub-warehouses of a warehouse (no employee, parent = this warehouse).")
            .RequirePermission(LegacyMenus.Warehouse, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        var lookups = group.MapGroup("lookups");

        lookups.MapGet("parent-warehouses", GetParentWarehousesAsync)
            .WithName("GetWarehouseParentOptions")
            .WithSummary("Parent warehouse options: active, no employee, no parent; ordered by id.")
            .RequirePermission(LegacyMenus.Warehouse, PermissionLevel.View);

        lookups.MapGet("employees", GetEmployeesAsync)
            .WithName("GetWarehouseEmployeeOptions")
            .WithSummary("Employees with a last name, one row per employee type; ordered by id.")
            .RequirePermission(LegacyMenus.Warehouse, PermissionLevel.View);

        lookups.MapGet("countries", GetCountriesAsync)
            .WithName("GetWarehouseCountryOptions")
            .WithSummary("Active countries with their ZIP and phone masks.")
            .RequirePermission(LegacyMenus.Warehouse, PermissionLevel.View);

        lookups.MapGet("states", GetStatesAsync)
            .WithName("GetWarehouseStateOptions")
            .WithSummary("Active states, optionally of one country (?country=USA).")
            .RequirePermission(LegacyMenus.Warehouse, PermissionLevel.View);
    }

    private static async Task<Results<Ok<PagedResult<WarehouseDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IWarehouseService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<WarehouseDto>, ProblemHttpResult>> GetAsync(
        int whseId, IWarehouseService service, CancellationToken ct) =>
        (await service.GetAsync([whseId], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<WarehouseDto>, ProblemHttpResult>> CreateAsync(
        CreateWarehouseRequest request, IWarehouseService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { whseId = dto.WhseId });

    private static async Task<Results<Ok<WarehouseDto>, ProblemHttpResult>> UpdateAsync(
        int whseId, UpdateWarehouseRequest request, IWarehouseService service, CancellationToken ct) =>
        (await service.UpdateAsync([whseId], request, ct)).ToOk();

    private static async Task<Results<Ok<IReadOnlyList<SubWarehouseDto>>, ProblemHttpResult>> GetSubWarehousesAsync(
        int whseId, IWarehouseService service, CancellationToken ct) =>
        (await service.GetSubWarehousesAsync(whseId, ct)).ToOk();

    private static async Task<Ok<IReadOnlyList<ParentWarehouseOption>>> GetParentWarehousesAsync(IWarehouseService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetParentWarehousesAsync(ct));

    private static async Task<Ok<IReadOnlyList<WarehouseEmployeeOption>>> GetEmployeesAsync(IWarehouseService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetEmployeesAsync(ct));

    private static async Task<Ok<IReadOnlyList<WarehouseCountryOption>>> GetCountriesAsync(IWarehouseService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetCountriesAsync(ct));

    private static async Task<Ok<IReadOnlyList<WarehouseStateOption>>> GetStatesAsync(
        string? country, IWarehouseService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetStatesAsync(country, ct));
}
