using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Security.Contracts;
using Acuative.InsideEdge.Application.Setup.Security.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Security;

/// <summary>Employee Role Details (legacy menu "Employee Role Details"): an employee's roles, their menus, and copying roles.</summary>
internal sealed class EmployeeRoleDetailsEndpoints : IEndpointGroup
{
    private const string Menu = LegacyMenus.EmployeeRoleDetails;

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/employee-role-details")
            .WithTags("Employee Role Details")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("employees/search", SearchAsync)
            .WithName("SearchEmployeeRoleDetailsEmployees")
            .WithSummary("Employees whose last name starts with the text (at most 200).")
            .RequirePermission(Menu, PermissionLevel.View);

        group.MapGet("employees/{employeeId:int}", GetEmployeeAsync)
            .WithName("GetEmployeeRoleDetails")
            .WithSummary("The employee and its roles.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("roles/{roleId:int}/menus", GetRoleMenusAsync)
            .WithName("GetEmployeeRoleDetailsMenus")
            .WithSummary("The menus of the role with its U/V/N permission on each (a tree by parentMenuId).")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("copy", CopyAsync)
            .WithName("CopyEmployeeRoles")
            .WithSummary("Add every role of one employee to another (roles it has are skipped; nothing is removed).")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem();
    }

    private static async Task<Ok<IReadOnlyList<EmployeeSearchResult>>> SearchAsync(string? lastName, IEmployeeRoleDetailsService service, CancellationToken ct) =>
        TypedResults.Ok(await service.SearchByLastNameAsync(lastName, ct));

    private static async Task<Results<Ok<EmployeeRolesDto>, ProblemHttpResult>> GetEmployeeAsync(
        int employeeId, IEmployeeRoleDetailsService service, CancellationToken ct) =>
        (await service.GetEmployeeAsync(employeeId, ct)).ToOk();

    private static async Task<Results<Ok<IReadOnlyList<RoleMenuNodeDto>>, ProblemHttpResult>> GetRoleMenusAsync(
        int roleId, IEmployeeRoleDetailsService service, CancellationToken ct) =>
        (await service.GetRoleMenusAsync(roleId, ct)).ToOk();

    private static async Task<Results<Ok<CopyEmployeeRolesResult>, ProblemHttpResult>> CopyAsync(
        CopyEmployeeRolesRequest request, IEmployeeRoleDetailsService service, CancellationToken ct) =>
        (await service.CopyRolesAsync(request, ct)).ToOk();
}
