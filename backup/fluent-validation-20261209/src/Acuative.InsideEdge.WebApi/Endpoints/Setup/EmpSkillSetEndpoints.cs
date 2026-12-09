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

internal sealed class EmpSkillSetEndpoints : IEndpointGroup
{
    private const string GetName = "GetEmpSkillSet";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/employee-skills")
            .WithTags("Employee Skill Codes")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetEmpSkillSetList")
            .WithSummary("List Employee Skill Codes (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.EmpSkillSet, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{empSkillCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Employee Skill Codes record.")
            .RequirePermission(LegacyMenus.EmpSkillSet, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateEmpSkillSet")
            .WithSummary("Create a Employee Skill Codes record.")
            .RequirePermission(LegacyMenus.EmpSkillSet, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{empSkillCd}", UpdateAsync)
            .WithName("UpdateEmpSkillSet")
            .WithSummary("Update a Employee Skill Codes record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.EmpSkillSet, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{empSkillCd}", DeleteAsync)
            .WithName("DeleteEmpSkillSet")
            .WithSummary("Deactivate a Employee Skill Codes record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.EmpSkillSet, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<EmpSkillSetDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IEmpSkillSetService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<EmpSkillSetDto>, ProblemHttpResult>> GetAsync(
        string empSkillCd, IEmpSkillSetService service, CancellationToken ct) =>
        (await service.GetAsync([empSkillCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<EmpSkillSetDto>, ProblemHttpResult>> CreateAsync(
        CreateEmpSkillSetRequest request, IEmpSkillSetService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { empSkillCd = dto.EmpSkillCd });

    private static async Task<Results<Ok<EmpSkillSetDto>, ProblemHttpResult>> UpdateAsync(
        string empSkillCd, UpdateEmpSkillSetRequest request, IEmpSkillSetService service, CancellationToken ct) =>
        (await service.UpdateAsync([empSkillCd], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        string empSkillCd, [FromHeader(Name = "If-Match")] string? ifMatch, IEmpSkillSetService service, CancellationToken ct) =>
        (await service.DeleteAsync([empSkillCd], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
