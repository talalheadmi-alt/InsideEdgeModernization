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

internal sealed class CcRptProjectStatusEndpoints : IEndpointGroup
{
    private const string GetName = "GetCcRptProjectStatus";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/automated-reports/project-status")
            .WithTags("Project Status Report")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetCcRptProjectStatusList")
            .WithSummary("List Project Status Report (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.CcRptProjectStatus, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{recordId:int}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Project Status Report record.")
            .RequirePermission(LegacyMenus.CcRptProjectStatus, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateCcRptProjectStatus")
            .WithSummary("Create a Project Status Report record.")
            .RequirePermission(LegacyMenus.CcRptProjectStatus, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{recordId:int}", UpdateAsync)
            .WithName("UpdateCcRptProjectStatus")
            .WithSummary("Update a Project Status Report record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.CcRptProjectStatus, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{recordId:int}", DeleteAsync)
            .WithName("DeleteCcRptProjectStatus")
            .WithSummary("Delete a Project Status Report record. Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.CcRptProjectStatus, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<CcRptProjectStatusDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, ICcRptProjectStatusService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<CcRptProjectStatusDto>, ProblemHttpResult>> GetAsync(
        int recordId, ICcRptProjectStatusService service, CancellationToken ct) =>
        (await service.GetAsync([recordId], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<CcRptProjectStatusDto>, ProblemHttpResult>> CreateAsync(
        CreateCcRptProjectStatusRequest request, ICcRptProjectStatusService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { recordId = dto.RecordId });

    private static async Task<Results<Ok<CcRptProjectStatusDto>, ProblemHttpResult>> UpdateAsync(
        int recordId, UpdateCcRptProjectStatusRequest request, ICcRptProjectStatusService service, CancellationToken ct) =>
        (await service.UpdateAsync([recordId], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        int recordId, [FromHeader(Name = "If-Match")] string? ifMatch, ICcRptProjectStatusService service, CancellationToken ct) =>
        (await service.DeleteAsync([recordId], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
