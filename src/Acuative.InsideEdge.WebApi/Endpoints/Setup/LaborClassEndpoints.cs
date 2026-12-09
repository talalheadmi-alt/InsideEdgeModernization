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

internal sealed class LaborClassEndpoints : IEndpointGroup
{
    private const string GetName = "GetLaborClass";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/labor-classes")
            .WithTags("Labor Class Codes")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetLaborClassList")
            .WithSummary("List Labor Class Codes (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.LaborClass, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{laborClassCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Labor Class Codes record.")
            .RequirePermission(LegacyMenus.LaborClass, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateLaborClass")
            .WithSummary("Create a Labor Class Codes record.")
            .RequirePermission(LegacyMenus.LaborClass, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{laborClassCd}", UpdateAsync)
            .WithName("UpdateLaborClass")
            .WithSummary("Update a Labor Class Codes record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.LaborClass, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{laborClassCd}", DeleteAsync)
            .WithName("DeleteLaborClass")
            .WithSummary("Deactivate a Labor Class Codes record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.LaborClass, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<LaborClassDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, ILaborClassService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<LaborClassDto>, ProblemHttpResult>> GetAsync(
        string laborClassCd, ILaborClassService service, CancellationToken ct) =>
        (await service.GetAsync([laborClassCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<LaborClassDto>, ProblemHttpResult>> CreateAsync(
        CreateLaborClassRequest request, ILaborClassService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { laborClassCd = dto.LaborClassCd });

    private static async Task<Results<Ok<LaborClassDto>, ProblemHttpResult>> UpdateAsync(
        string laborClassCd, UpdateLaborClassRequest request, ILaborClassService service, CancellationToken ct) =>
        (await service.UpdateAsync([laborClassCd], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        string laborClassCd, [FromHeader(Name = "If-Match")] string? ifMatch, ILaborClassService service, CancellationToken ct) =>
        (await service.DeleteAsync([laborClassCd], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
