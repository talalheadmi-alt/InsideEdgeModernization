using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using Acuative.InsideEdge.Application.Setup.Products.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Acuative.InsideEdge.WebApi.Models;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Products;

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
}
