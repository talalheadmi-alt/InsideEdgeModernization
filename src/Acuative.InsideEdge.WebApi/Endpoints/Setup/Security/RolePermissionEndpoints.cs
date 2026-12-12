using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Security.Contracts;
using Acuative.InsideEdge.Application.Setup.Security.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Security;

/// <summary>Role Permissions (legacy menu "Assign Permission"): U/V/N of a role on menus and operations (role_oper_perm).</summary>
internal sealed class RolePermissionEndpoints : IEndpointGroup
{
    private const string Menu = LegacyMenus.AssignPermission;

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/role-permissions")
            .WithTags("Role Permissions")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("roles", GetRolesAsync)
            .WithName("GetRolePermissionRoles")
            .WithSummary("All roles ordered by name.")
            .RequirePermission(Menu, PermissionLevel.View);

        group.MapGet("{roleId:int}", GetAsync)
            .WithName("GetRolePermissions")
            .WithSummary("The role's permission on every menu and on the other operations.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("{roleId:int}", SaveAsync)
            .WithName("SaveRolePermissions")
            .WithSummary("Save the changed permissions together. Each change sends the rowVersion it read.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Ok<IReadOnlyList<RoleOption>>> GetRolesAsync(IRolePermissionService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetRolesAsync(ct));

    private static async Task<Results<Ok<RolePermissionsDto>, ProblemHttpResult>> GetAsync(int roleId, IRolePermissionService service, CancellationToken ct) =>
        (await service.GetAsync(roleId, ct)).ToOk();

    private static async Task<Results<Ok<SaveRolePermissionsResult>, ProblemHttpResult>> SaveAsync(
        int roleId, SaveRolePermissionsRequest request, IRolePermissionService service, CancellationToken ct) =>
        (await service.SaveAsync(roleId, request, ct)).ToOk();
}
