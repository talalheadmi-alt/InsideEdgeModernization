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

internal sealed class SeverityLevelEndpoints : IEndpointGroup
{
    private const string GetName = "GetSeverityLevel";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/severity-levels")
            .WithTags("Severity Levels")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetSeverityLevelList")
            .WithSummary("List Severity Levels (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.SeverityLevel, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{severityLevelId:int}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Severity Levels record.")
            .RequirePermission(LegacyMenus.SeverityLevel, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateSeverityLevel")
            .WithSummary("Create a Severity Levels record.")
            .RequirePermission(LegacyMenus.SeverityLevel, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{severityLevelId:int}", UpdateAsync)
            .WithName("UpdateSeverityLevel")
            .WithSummary("Update a Severity Levels record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.SeverityLevel, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{severityLevelId:int}", DeleteAsync)
            .WithName("DeleteSeverityLevel")
            .WithSummary("Deactivate a Severity Levels record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.SeverityLevel, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<SeverityLevelDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, ISeverityLevelService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<SeverityLevelDto>, ProblemHttpResult>> GetAsync(
        byte severityLevelId, ISeverityLevelService service, CancellationToken ct) =>
        (await service.GetAsync([severityLevelId], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<SeverityLevelDto>, ProblemHttpResult>> CreateAsync(
        CreateSeverityLevelRequest request, ISeverityLevelService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { severityLevelId = dto.SeverityLevelId });

    private static async Task<Results<Ok<SeverityLevelDto>, ProblemHttpResult>> UpdateAsync(
        byte severityLevelId, UpdateSeverityLevelRequest request, ISeverityLevelService service, CancellationToken ct) =>
        (await service.UpdateAsync([severityLevelId], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        byte severityLevelId, [FromHeader(Name = "If-Match")] string? ifMatch, ISeverityLevelService service, CancellationToken ct) =>
        (await service.DeleteAsync([severityLevelId], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
