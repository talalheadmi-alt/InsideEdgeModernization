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

internal sealed class EmpTypeEndpoints : IEndpointGroup
{
    private const string GetName = "GetEmpType";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/employee-types")
            .WithTags("Employee Types")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetEmpTypeList")
            .WithSummary("List Employee Types (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.EmpType, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{empTypeCd}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Employee Types record.")
            .RequirePermission(LegacyMenus.EmpType, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateEmpType")
            .WithSummary("Create a Employee Types record.")
            .RequirePermission(LegacyMenus.EmpType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{empTypeCd}", UpdateAsync)
            .WithName("UpdateEmpType")
            .WithSummary("Update a Employee Types record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.EmpType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{empTypeCd}", DeleteAsync)
            .WithName("DeleteEmpType")
            .WithSummary("Deactivate a Employee Types record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.EmpType, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<EmpTypeDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IEmpTypeService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<EmpTypeDto>, ProblemHttpResult>> GetAsync(
        string empTypeCd, IEmpTypeService service, CancellationToken ct) =>
        (await service.GetAsync([empTypeCd], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<EmpTypeDto>, ProblemHttpResult>> CreateAsync(
        CreateEmpTypeRequest request, IEmpTypeService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { empTypeCd = dto.EmpTypeCd });

    private static async Task<Results<Ok<EmpTypeDto>, ProblemHttpResult>> UpdateAsync(
        string empTypeCd, UpdateEmpTypeRequest request, IEmpTypeService service, CancellationToken ct) =>
        (await service.UpdateAsync([empTypeCd], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        string empTypeCd, [FromHeader(Name = "If-Match")] string? ifMatch, IEmpTypeService service, CancellationToken ct) =>
        (await service.DeleteAsync([empTypeCd], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
