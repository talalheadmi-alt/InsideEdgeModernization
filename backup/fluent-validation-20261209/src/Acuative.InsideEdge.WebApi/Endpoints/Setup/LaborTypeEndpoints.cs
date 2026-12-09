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

internal sealed class LaborTypeEndpoints : IEndpointGroup
{
    private const string GetName = "GetLaborType";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/labor-types")
            .WithTags("Labor Code Types")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetLaborTypeList")
            .WithSummary("List Labor Code Types (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.LaborType, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{laborTypeCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Labor Code Types record.")
            .RequirePermission(LegacyMenus.LaborType, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateLaborType")
            .WithSummary("Create a Labor Code Types record.")
            .RequirePermission(LegacyMenus.LaborType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{laborTypeCd}", UpdateAsync)
            .WithName("UpdateLaborType")
            .WithSummary("Update a Labor Code Types record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.LaborType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{laborTypeCd}", DeleteAsync)
            .WithName("DeleteLaborType")
            .WithSummary("Deactivate a Labor Code Types record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.LaborType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<LaborTypeDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, ILaborTypeService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<LaborTypeDto>, ProblemHttpResult>> GetAsync(
        string laborTypeCd, ILaborTypeService service, CancellationToken ct) =>
        (await service.GetAsync([laborTypeCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<LaborTypeDto>, ProblemHttpResult>> CreateAsync(
        CreateLaborTypeRequest request, ILaborTypeService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { laborTypeCd = dto.LaborTypeCd });

    private static async Task<Results<Ok<LaborTypeDto>, ProblemHttpResult>> UpdateAsync(
        string laborTypeCd, UpdateLaborTypeRequest request, ILaborTypeService service, CancellationToken ct) =>
        (await service.UpdateAsync([laborTypeCd], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        string laborTypeCd, [FromHeader(Name = "If-Match")] string? ifMatch, ILaborTypeService service, CancellationToken ct) =>
        (await service.DeleteAsync([laborTypeCd], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
