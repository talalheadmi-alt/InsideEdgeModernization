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

internal sealed class CcRptOpenLaborEndpoints : IEndpointGroup
{
    private const string GetName = "GetCcRptOpenLabor";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/automated-reports/open-labor")
            .WithTags("Open Labor Report")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetCcRptOpenLaborList")
            .WithSummary("List Open Labor Report (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.CcRptOpenLabor, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{recordId:int}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Open Labor Report record.")
            .RequirePermission(LegacyMenus.CcRptOpenLabor, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateCcRptOpenLabor")
            .WithSummary("Create a Open Labor Report record.")
            .RequirePermission(LegacyMenus.CcRptOpenLabor, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{recordId:int}", UpdateAsync)
            .WithName("UpdateCcRptOpenLabor")
            .WithSummary("Update a Open Labor Report record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.CcRptOpenLabor, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{recordId:int}", DeleteAsync)
            .WithName("DeleteCcRptOpenLabor")
            .WithSummary("Delete a Open Labor Report record. Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.CcRptOpenLabor, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<CcRptOpenLaborDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, ICcRptOpenLaborService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<CcRptOpenLaborDto>, ProblemHttpResult>> GetAsync(
        int recordId, ICcRptOpenLaborService service, CancellationToken ct) =>
        (await service.GetAsync([recordId], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<CcRptOpenLaborDto>, ProblemHttpResult>> CreateAsync(
        CreateCcRptOpenLaborRequest request, ICcRptOpenLaborService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { recordId = dto.RecordId });

    private static async Task<Results<Ok<CcRptOpenLaborDto>, ProblemHttpResult>> UpdateAsync(
        int recordId, UpdateCcRptOpenLaborRequest request, ICcRptOpenLaborService service, CancellationToken ct) =>
        (await service.UpdateAsync([recordId], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        int recordId, [FromHeader(Name = "If-Match")] string? ifMatch, ICcRptOpenLaborService service, CancellationToken ct) =>
        (await service.DeleteAsync([recordId], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
