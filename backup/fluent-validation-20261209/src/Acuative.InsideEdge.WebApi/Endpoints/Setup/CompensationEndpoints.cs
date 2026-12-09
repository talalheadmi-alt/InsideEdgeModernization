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

internal sealed class CompensationEndpoints : IEndpointGroup
{
    private const string GetName = "GetCompensation";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/compensation-types")
            .WithTags("Compensation Types")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetCompensationList")
            .WithSummary("List Compensation Types (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.Compensation, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{compCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Compensation Types record.")
            .RequirePermission(LegacyMenus.Compensation, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateCompensation")
            .WithSummary("Create a Compensation Types record.")
            .RequirePermission(LegacyMenus.Compensation, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{compCd}", UpdateAsync)
            .WithName("UpdateCompensation")
            .WithSummary("Update a Compensation Types record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.Compensation, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{compCd}", DeleteAsync)
            .WithName("DeleteCompensation")
            .WithSummary("Deactivate a Compensation Types record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.Compensation, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<CompensationDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, ICompensationService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<CompensationDto>, ProblemHttpResult>> GetAsync(
        string compCd, ICompensationService service, CancellationToken ct) =>
        (await service.GetAsync([compCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<CompensationDto>, ProblemHttpResult>> CreateAsync(
        CreateCompensationRequest request, ICompensationService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { compCd = dto.CompCd });

    private static async Task<Results<Ok<CompensationDto>, ProblemHttpResult>> UpdateAsync(
        string compCd, UpdateCompensationRequest request, ICompensationService service, CancellationToken ct) =>
        (await service.UpdateAsync([compCd], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        string compCd, [FromHeader(Name = "If-Match")] string? ifMatch, ICompensationService service, CancellationToken ct) =>
        (await service.DeleteAsync([compCd], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
