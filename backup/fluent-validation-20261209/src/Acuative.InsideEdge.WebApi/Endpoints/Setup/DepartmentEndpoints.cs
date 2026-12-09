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

internal sealed class DepartmentEndpoints : IEndpointGroup
{
    private const string GetName = "GetDepartment";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/departments")
            .WithTags("Department Codes")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .WithName("GetDepartmentList")
            .WithSummary("List Department Codes (paged; search, sort and filter by field).")
            .RequirePermission(LegacyMenus.Department, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("{deptId}", GetAsync)
            .WithName(GetName)
            .WithSummary("Get one Department Codes record.")
            .RequirePermission(LegacyMenus.Department, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateDepartment")
            .WithSummary("Create a Department Codes record.")
            .RequirePermission(LegacyMenus.Department, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("{deptId}", UpdateAsync)
            .WithName("UpdateDepartment")
            .WithSummary("Update a Department Codes record. Send the rowVersion you read; keys cannot change.")
            .RequirePermission(LegacyMenus.Department, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{deptId}", DeleteAsync)
            .WithName("DeleteDepartment")
            .WithSummary("Deactivate a Department Codes record (active flag set to N). Send its rowVersion in If-Match.")
            .RequirePermission(LegacyMenus.Department, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PagedResult<DepartmentDto>>, ProblemHttpResult>> GetListAsync(
        [AsParameters] ListQuery query, HttpRequest httpRequest, IDepartmentService service, CancellationToken ct) =>
        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();

    private static async Task<Results<Ok<DepartmentDto>, ProblemHttpResult>> GetAsync(
        string deptId, IDepartmentService service, CancellationToken ct) =>
        (await service.GetAsync([deptId], ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<DepartmentDto>, ProblemHttpResult>> CreateAsync(
        CreateDepartmentRequest request, IDepartmentService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { deptId = dto.DeptId });

    private static async Task<Results<Ok<DepartmentDto>, ProblemHttpResult>> UpdateAsync(
        string deptId, UpdateDepartmentRequest request, IDepartmentService service, CancellationToken ct) =>
        (await service.UpdateAsync([deptId], request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        string deptId, [FromHeader(Name = "If-Match")] string? ifMatch, IDepartmentService service, CancellationToken ct) =>
        (await service.DeleteAsync([deptId], RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();
}
