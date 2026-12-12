using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.AutomatedReports.Contracts;
using Acuative.InsideEdge.Application.Setup.AutomatedReports.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Acuative.InsideEdge.WebApi.Models;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.AutomatedReports;

internal sealed class CcRptClientInvLevelsEndpoints : IEndpointGroup
{
    private const string GetName = "GetCcRptClientInvLevels";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/automated-reports/client-inventory-levels")
            .WithTags("Client Inventory Levels Report")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetCcRptClientInvLevelsList")
            .WithSummary("List Client Inventory Levels Report (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.CcRptClientInvLevels, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{recordId:int}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Client Inventory Levels Report record.")
            .RequirePermission(LegacyMenus.CcRptClientInvLevels, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateCcRptClientInvLevels")
            .WithSummary("Create a Client Inventory Levels Report record.")
            .RequirePermission(LegacyMenus.CcRptClientInvLevels, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{recordId:int}", UpdateAsync)
            .WithName("UpdateCcRptClientInvLevels")
            .WithSummary("Update a Client Inventory Levels Report record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.CcRptClientInvLevels, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{recordId:int}", DeleteAsync)
            .WithName("DeleteCcRptClientInvLevels")
            .WithSummary("Delete a Client Inventory Levels Report record. Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.CcRptClientInvLevels, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<CcRptClientInvLevelsDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, ICcRptClientInvLevelsService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<CcRptClientInvLevelsDto>, ProblemHttpResult>> GetAsync(
        int recordId, ICcRptClientInvLevelsService service, CancellationToken ct) =>
        (await service.GetAsync([recordId], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<CcRptClientInvLevelsDto>, ProblemHttpResult>> CreateAsync(
        CreateCcRptClientInvLevelsRequest request, ICcRptClientInvLevelsService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { recordId = dto.RecordId });

    private static async Task<Results<Ok<CcRptClientInvLevelsDto>, ProblemHttpResult>> UpdateAsync(
        int recordId, UpdateCcRptClientInvLevelsRequest request, ICcRptClientInvLevelsService service, CancellationToken ct) =>
        (await service.UpdateAsync([recordId], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        int recordId, [FromHeader(Name = "If-Match")] string? ifMatch, ICcRptClientInvLevelsService service, CancellationToken ct) =>
        (await service.DeleteAsync([recordId], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
