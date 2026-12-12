using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Security.Contracts;
using Acuative.InsideEdge.Application.Setup.Security.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Security;

/// <summary>Role Employee Association (legacy menu "Role Employee Association"): the employees of a role (role_emp).</summary>
internal sealed class RoleEmployeeAssociationEndpoints : IEndpointGroup
{
    private const string Menu = LegacyMenus.RoleEmployeeAssociation;

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/role-employee-association")
            .WithTags("Employee Role Association")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("roles", GetRolesAsync)
            .WithName("GetRoleEmployeeRoles")
            .WithSummary("All roles ordered by name.")
            .RequirePermission(Menu, PermissionLevel.View);

        group.MapGet("{roleId:int}/employees", GetEmployeesAsync)
            .WithName("GetRoleEmployees")
            .WithSummary("Employees in the role, and active employees not in it (?filterBy=type|title&code=...).")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("{roleId:int}/employees", SaveAsync)
            .WithName("SaveRoleEmployees")
            .WithSummary("Add and remove employees of the role together.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        var lookups = group.MapGroup("lookups");
        lookups.MapGet("employee-types", GetEmployeeTypesAsync)
            .WithName("GetRoleEmployeeTypes")
            .WithSummary("Active employee types.")
            .RequirePermission(Menu, PermissionLevel.View);
        lookups.MapGet("employee-titles", GetEmployeeTitlesAsync)
            .WithName("GetRoleEmployeeTitles")
            .WithSummary("Every employee title.")
            .RequirePermission(Menu, PermissionLevel.View);
    }

    private static async Task<Ok<IReadOnlyList<RoleOption>>> GetRolesAsync(IRoleEmployeeAssociationService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetRolesAsync(ct));

    private static async Task<Results<Ok<RoleEmployeesDto>, ProblemHttpResult>> GetEmployeesAsync(
        int roleId, string? filterBy, string? code, IRoleEmployeeAssociationService service, CancellationToken ct) =>
        (await service.GetEmployeesAsync(roleId, filterBy, code, ct)).ToOk();

    private static async Task<Results<Ok<SaveRoleEmployeesResult>, ProblemHttpResult>> SaveAsync(
        int roleId, SaveRoleEmployeesRequest request, IRoleEmployeeAssociationService service, CancellationToken ct) =>
        (await service.SaveAsync(roleId, request, ct)).ToOk();

    private static async Task<Ok<IReadOnlyList<EmployeeTypeOption>>> GetEmployeeTypesAsync(IRoleEmployeeAssociationService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetEmployeeTypesAsync(ct));

    private static async Task<Ok<IReadOnlyList<EmployeeTitleOption>>> GetEmployeeTitlesAsync(IRoleEmployeeAssociationService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetEmployeeTitlesAsync(ct));
}
