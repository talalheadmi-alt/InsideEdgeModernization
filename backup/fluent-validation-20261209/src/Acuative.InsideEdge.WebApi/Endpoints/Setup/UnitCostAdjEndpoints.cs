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

internal sealed class UnitCostAdjEndpoints : IEndpointGroup
{
    private const string GetName = "GetUnitCostAdj";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/unit-cost-adjustments")
            .WithTags("Unit Cost Adjustment Codes")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetUnitCostAdjList")
            .WithSummary("List Unit Cost Adjustment Codes (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.UnitCostAdj, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{unitCostAdjCd:int}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Unit Cost Adjustment Codes record.")
            .RequirePermission(LegacyMenus.UnitCostAdj, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateUnitCostAdj")
            .WithSummary("Create a Unit Cost Adjustment Codes record.")
            .RequirePermission(LegacyMenus.UnitCostAdj, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{unitCostAdjCd:int}", UpdateAsync)
            .WithName("UpdateUnitCostAdj")
            .WithSummary("Update a Unit Cost Adjustment Codes record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.UnitCostAdj, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{unitCostAdjCd:int}", DeleteAsync)
            .WithName("DeleteUnitCostAdj")
            .WithSummary("Deactivate a Unit Cost Adjustment Codes record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.UnitCostAdj, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<UnitCostAdjDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IUnitCostAdjService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<UnitCostAdjDto>, ProblemHttpResult>> GetAsync(
        byte unitCostAdjCd, IUnitCostAdjService service, CancellationToken ct) =>
        (await service.GetAsync([unitCostAdjCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<UnitCostAdjDto>, ProblemHttpResult>> CreateAsync(
        CreateUnitCostAdjRequest request, IUnitCostAdjService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { unitCostAdjCd = dto.UnitCostAdjCd });

    private static async Task<Results<Ok<UnitCostAdjDto>, ProblemHttpResult>> UpdateAsync(
        byte unitCostAdjCd, UpdateUnitCostAdjRequest request, IUnitCostAdjService service, CancellationToken ct) =>
        (await service.UpdateAsync([unitCostAdjCd], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        byte unitCostAdjCd, [FromHeader(Name = "If-Match")] string? ifMatch, IUnitCostAdjService service, CancellationToken ct) =>
        (await service.DeleteAsync([unitCostAdjCd], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
