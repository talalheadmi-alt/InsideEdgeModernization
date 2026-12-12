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

internal sealed class BinEndpoints : IEndpointGroup
{
    private const string GetName = "GetBin";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/bins")
            .WithTags("Bins")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetBinList")
            .WithSummary("List Bins (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.Bin, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{rack}/{upright:int}/{shelf}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Bins record.")
            .RequirePermission(LegacyMenus.Bin, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateBin")
            .WithSummary("Create a Bins record.")
            .RequirePermission(LegacyMenus.Bin, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{rack}/{upright:int}/{shelf}", UpdateAsync)
            .WithName("UpdateBin")
            .WithSummary("Update a Bins record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.Bin, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<BinDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IBinService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<BinDto>, ProblemHttpResult>> GetAsync(
        string rack, byte upright, string shelf, IBinService service, CancellationToken ct) =>
        (await service.GetAsync([rack, upright, shelf], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<BinDto>, ProblemHttpResult>> CreateAsync(
        CreateBinRequest request, IBinService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { rack = dto.Rack, upright = dto.Upright, shelf = dto.Shelf });

    private static async Task<Results<Ok<BinDto>, ProblemHttpResult>> UpdateAsync(
        string rack, byte upright, string shelf, UpdateBinRequest request, IBinService service, CancellationToken ct) =>
        (await service.UpdateAsync([rack, upright, shelf], request, ct)).ToOk();
}
