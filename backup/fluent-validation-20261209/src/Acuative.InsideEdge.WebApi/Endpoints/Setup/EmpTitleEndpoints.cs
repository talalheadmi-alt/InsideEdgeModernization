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

internal sealed class EmpTitleEndpoints : IEndpointGroup
{
    private const string GetName = "GetEmpTitle";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/employee-titles")
            .WithTags("Employee Title Codes")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetEmpTitleList")
            .WithSummary("List Employee Title Codes (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.EmpTitle, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{empTitleCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Employee Title Codes record.")
            .RequirePermission(LegacyMenus.EmpTitle, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateEmpTitle")
            .WithSummary("Create a Employee Title Codes record.")
            .RequirePermission(LegacyMenus.EmpTitle, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{empTitleCd}", UpdateAsync)
            .WithName("UpdateEmpTitle")
            .WithSummary("Update a Employee Title Codes record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.EmpTitle, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{empTitleCd}", DeleteAsync)
            .WithName("DeleteEmpTitle")
            .WithSummary("Deactivate a Employee Title Codes record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.EmpTitle, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<EmpTitleDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IEmpTitleService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<EmpTitleDto>, ProblemHttpResult>> GetAsync(
        string empTitleCd, IEmpTitleService service, CancellationToken ct) =>
        (await service.GetAsync([empTitleCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<EmpTitleDto>, ProblemHttpResult>> CreateAsync(
        CreateEmpTitleRequest request, IEmpTitleService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { empTitleCd = dto.EmpTitleCd });

    private static async Task<Results<Ok<EmpTitleDto>, ProblemHttpResult>> UpdateAsync(
        string empTitleCd, UpdateEmpTitleRequest request, IEmpTitleService service, CancellationToken ct) =>
        (await service.UpdateAsync([empTitleCd], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        string empTitleCd, [FromHeader(Name = "If-Match")] string? ifMatch, IEmpTitleService service, CancellationToken ct) =>
        (await service.DeleteAsync([empTitleCd], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
