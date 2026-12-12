using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Labor.Contracts;
using Acuative.InsideEdge.Application.Setup.Labor.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Acuative.InsideEdge.WebApi.Models;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Labor;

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
}
