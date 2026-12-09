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

internal sealed class StockingStatusEndpoints : IEndpointGroup
{
    private const string GetName = "GetStockingStatus";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/stocking-codes")
            .WithTags("Stocking Codes")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetStockingStatusList")
            .WithSummary("List Stocking Codes (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.StockingStatus, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{stockingCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Stocking Codes record.")
            .RequirePermission(LegacyMenus.StockingStatus, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateStockingStatus")
            .WithSummary("Create a Stocking Codes record.")
            .RequirePermission(LegacyMenus.StockingStatus, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{stockingCd}", UpdateAsync)
            .WithName("UpdateStockingStatus")
            .WithSummary("Update a Stocking Codes record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.StockingStatus, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{stockingCd}", DeleteAsync)
            .WithName("DeleteStockingStatus")
            .WithSummary("Deactivate a Stocking Codes record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.StockingStatus, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<StockingStatusDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IStockingStatusService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<StockingStatusDto>, ProblemHttpResult>> GetAsync(
        string stockingCd, IStockingStatusService service, CancellationToken ct) =>
        (await service.GetAsync([stockingCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<StockingStatusDto>, ProblemHttpResult>> CreateAsync(
        CreateStockingStatusRequest request, IStockingStatusService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { stockingCd = dto.StockingCd });

    private static async Task<Results<Ok<StockingStatusDto>, ProblemHttpResult>> UpdateAsync(
        string stockingCd, UpdateStockingStatusRequest request, IStockingStatusService service, CancellationToken ct) =>
        (await service.UpdateAsync([stockingCd], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        string stockingCd, [FromHeader(Name = "If-Match")] string? ifMatch, IStockingStatusService service, CancellationToken ct) =>
        (await service.DeleteAsync([stockingCd], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
