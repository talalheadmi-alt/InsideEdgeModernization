using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.ReferenceCodes.Contracts;
using Acuative.InsideEdge.Application.Setup.ReferenceCodes.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Acuative.InsideEdge.WebApi.Models;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.ReferenceCodes;

internal sealed class StatusEndpoints : IEndpointGroup
{
    private const string GetName = "GetStatus";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/status-codes")
            .WithTags("Status Codes")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetStatusList")
            .WithSummary("List Status Codes (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.Status, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{statusCd}/{statusTypeInd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Status Codes record.")
            .RequirePermission(LegacyMenus.Status, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateStatus")
            .WithSummary("Create a Status Codes record.")
            .RequirePermission(LegacyMenus.Status, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{statusCd}/{statusTypeInd}", UpdateAsync)
            .WithName("UpdateStatus")
            .WithSummary("Update a Status Codes record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.Status, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<StatusDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IStatusService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<StatusDto>, ProblemHttpResult>> GetAsync(
        string statusCd, string statusTypeInd, IStatusService service, CancellationToken ct) =>
        (await service.GetAsync([statusCd, statusTypeInd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<StatusDto>, ProblemHttpResult>> CreateAsync(
        CreateStatusRequest request, IStatusService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { statusCd = dto.StatusCd, statusTypeInd = dto.StatusTypeInd });

    private static async Task<Results<Ok<StatusDto>, ProblemHttpResult>> UpdateAsync(
        string statusCd, string statusTypeInd, UpdateStatusRequest request, IStatusService service, CancellationToken ct) =>
        (await service.UpdateAsync([statusCd, statusTypeInd], request, ct)).ToOk();
}
