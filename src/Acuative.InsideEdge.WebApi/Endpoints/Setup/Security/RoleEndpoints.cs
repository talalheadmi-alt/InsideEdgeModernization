using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Security.Contracts;
using Acuative.InsideEdge.Application.Setup.Security.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Security;

/// <summary>
/// Role Master (legacy menu "Role Master"): the roles (dbo.role). Delete removes the role's permissions and employee
/// assignments too, like the legacy screen. Hand-written endpoints.
/// </summary>
internal sealed class RoleEndpoints : IEndpointGroup
{
    private const string Menu = LegacyMenus.RoleMaster;
    private const string GetName = "GetRole";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/roles")
            .WithTags("Role Master")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetPageAsync)
            .WithName("GetRoles")
            .WithSummary("A page of the roles ordered by name, with the number of employees in each (?search=&page=&pageSize=).")
            .RequirePermission(Menu, PermissionLevel.View);

        group.MapGet("{roleId:int}", GetAsync)
            .WithName(GetName)
            .WithSummary("One role.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateRole")
            .WithSummary("Create a role; it gets None on every operation.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem();

        group.MapPut("{roleId:int}", UpdateAsync)
            .WithName("UpdateRole")
            .WithSummary("Update a role. Send the rowVersion you read.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("{roleId:int}", DeleteAsync)
            .WithName("DeleteRole")
            .WithSummary("Delete a role with its permissions and employee assignments.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<Ok<PagedResult<RoleDto>>> GetPageAsync(
        string? search, int? page, int? pageSize, IRoleService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetPageAsync(new PageRequest { Page = page ?? 1, PageSize = pageSize ?? PageRequest.DefaultPageSize, Search = search }, ct));

    private static async Task<Results<Ok<RoleDto>, ProblemHttpResult>> GetAsync(int roleId, IRoleService service, CancellationToken ct) =>
        (await service.GetAsync(roleId, ct)).ToOk();

    private static async Task<Results<CreatedAtRoute<RoleDto>, ProblemHttpResult>> CreateAsync(
        CreateRoleRequest request, IRoleService service, CancellationToken ct) =>
        (await service.CreateAsync(request, ct)).ToCreated(GetName, dto => new { roleId = dto.RoleId });

    private static async Task<Results<Ok<RoleDto>, ProblemHttpResult>> UpdateAsync(
        int roleId, UpdateRoleRequest request, IRoleService service, CancellationToken ct) =>
        (await service.UpdateAsync(roleId, request, ct)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(int roleId, IRoleService service, CancellationToken ct) =>
        (await service.DeleteAsync(roleId, ct)).ToNoContent();
}
