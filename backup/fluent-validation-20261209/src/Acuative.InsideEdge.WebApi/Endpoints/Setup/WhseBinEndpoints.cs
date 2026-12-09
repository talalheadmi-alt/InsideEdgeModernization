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

internal sealed class WhseBinEndpoints : IEndpointGroup
{
    private const string GetName = "GetWhseBin";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/warehouse-bins")
            .WithTags("Warehouse Bin Locations")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetWhseBinList")
            .WithSummary("List Warehouse Bin Locations (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.WhseBin, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{whseId:int}/{rack}/{upright:int}/{shelf}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Warehouse Bin Locations record.")
            .RequirePermission(LegacyMenus.WhseBin, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateWhseBin")
            .WithSummary("Create a Warehouse Bin Locations record.")
            .RequirePermission(LegacyMenus.WhseBin, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{whseId:int}/{rack}/{upright:int}/{shelf}", UpdateAsync)
            .WithName("UpdateWhseBin")
            .WithSummary("Update a Warehouse Bin Locations record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.WhseBin, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{whseId:int}/{rack}/{upright:int}/{shelf}", DeleteAsync)
            .WithName("DeleteWhseBin")
            .WithSummary("Deactivate a Warehouse Bin Locations record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.WhseBin, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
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

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        int whseId, string rack, byte upright, string shelf, [FromHeader(Name = "If-Match")] string? ifMatch, IWhseBinService service, CancellationToken ct) =>
        (await service.DeleteAsync([whseId, rack, upright, shelf], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
