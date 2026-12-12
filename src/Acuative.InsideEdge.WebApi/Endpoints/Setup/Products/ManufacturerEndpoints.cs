using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using Acuative.InsideEdge.Application.Setup.Products.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Acuative.InsideEdge.WebApi.Models;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Products;

/// <summary>Manufacturers (legacy menu "Manufacturer"). Hand-written; no DELETE (deactivate with activeInd = N).</summary>
internal sealed class ManufacturerEndpoints : IEndpointGroup
{
    private const string GetName = "GetManufacturer";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/manufacturers")
            .WithTags("Manufacturers")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetManufacturerList")
            .WithSummary("List manufacturers (paged; search, sort and filter by field, for example ?manufId=12).")
            .RequirePermission(LegacyMenus.Manufacturer, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{manufId:int}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one manufacturer.")
            .RequirePermission(LegacyMenus.Manufacturer, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateManufacturer")
            .WithSummary("Create a manufacturer (the id is generated).")
            .RequirePermission(LegacyMenus.Manufacturer, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{manufId:int}", UpdateAsync)
            .WithName("UpdateManufacturer")
            .WithSummary("Update a manufacturer. Send the rowVersion you read.")
            .RequirePermission(LegacyMenus.Manufacturer, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        var lookups = group.MapGroup("lookups");
        lookups.MapGet("countries", GetCountriesAsync)
            .WithName("GetManufacturerCountryOptions")
            .WithSummary("Active countries with their ZIP and phone masks.")
            .RequirePermission(LegacyMenus.Manufacturer, PermissionLevel.View);
        lookups.MapGet("states", GetStatesAsync)
            .WithName("GetManufacturerStateOptions")
            .WithSummary("Active states, optionally of one country (?country=US).")
            .RequirePermission(LegacyMenus.Manufacturer, PermissionLevel.View);
    }

    private static async Task<Results<Ok<PagedResult<ManufacturerDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IManufacturerService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<ManufacturerDto>, ProblemHttpResult>> GetAsync(
        int manufId, IManufacturerService service, CancellationToken ct) =>
        (await service.GetAsync([manufId], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<ManufacturerDto>, ProblemHttpResult>> CreateAsync(
        CreateManufacturerRequest request, IManufacturerService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { manufId = dto.ManufId });

    private static async Task<Results<Ok<ManufacturerDto>, ProblemHttpResult>> UpdateAsync(
        int manufId, UpdateManufacturerRequest request, IManufacturerService service, CancellationToken ct) =>
        (await service.UpdateAsync([manufId], request, ct)).ToOk();

    private static async Task<Ok<IReadOnlyList<WarehouseCountryOption>>> GetCountriesAsync(IManufacturerService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetCountriesAsync(ct));

    private static async Task<Ok<IReadOnlyList<WarehouseStateOption>>> GetStatesAsync(
        string? country, IManufacturerService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetStatesAsync(country, ct));
}
