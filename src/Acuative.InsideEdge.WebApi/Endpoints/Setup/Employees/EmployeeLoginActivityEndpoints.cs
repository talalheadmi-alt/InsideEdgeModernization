using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Employees;

/// <summary>
/// Employee Login Activity (legacy menu "EmpLoginActivity"): search the login activity (paged, a date range is always
/// applied to a search of all employees) and reset an employee's password. Not a setup table: hand-written endpoints.
/// </summary>
internal sealed class EmployeeLoginActivityEndpoints : IEndpointGroup
{
    private const string Menu = LegacyMenus.EmployeeLoginActivity;

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/employee-login-activity")
            .WithTags("Employee Login Activity")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", SearchAsync)
            .WithName("SearchEmployeeLoginActivity")
            .WithSummary("Login activity (paged). Without an employee the last 30 days are searched; a range of all employees is at most 366 days.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("employees/search", SearchEmployeesAsync)
            .WithName("SearchEmployeeLoginActivityEmployees")
            .WithSummary("Employees whose last name starts with the text (at most 200).")
            .RequirePermission(Menu, PermissionLevel.View);

        group.MapGet("employees/{employeeId:int}", GetEmployeeAsync)
            .WithName("GetEmployeeLoginActivityEmployee")
            .WithSummary("The employee of the Reset Password mode: name, email address, active flag and last update.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapPost("employees/{employeeId:int}/reset-password", ResetPasswordAsync)
            .WithName("ResetEmployeePassword")
            .WithSummary("Set a temporary password and email it to the employee. The password is never returned.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapGet("lookups/activity-types", GetActivityTypes)
            .WithName("GetLoginActivityTypes")
            .WithSummary("The activity types of the search.")
            .RequirePermission(Menu, PermissionLevel.View);
    }

    private static async Task<Results<Ok<PagedResult<LoginActivityRowDto>>, ProblemHttpResult>> SearchAsync(
        int? employeeId, string? activityType, DateTime? startDate, DateTime? endDate, int? page, int? pageSize,
        IEmployeeLoginActivityService service, CancellationToken ct) =>
        (await service.SearchAsync(employeeId, activityType, startDate, endDate, page ?? 1, pageSize ?? PageRequest.DefaultPageSize, ct)).ToOk();

    private static async Task<Ok<IReadOnlyList<EmployeeSearchResult>>> SearchEmployeesAsync(
        string? lastName, IEmployeeLoginActivityService service, CancellationToken ct) =>
        TypedResults.Ok(await service.SearchByLastNameAsync(lastName, ct));

    private static async Task<Results<Ok<LoginActivityEmployeeDto>, ProblemHttpResult>> GetEmployeeAsync(
        int employeeId, IEmployeeLoginActivityService service, CancellationToken ct) =>
        (await service.GetEmployeeAsync(employeeId, ct)).ToOk();

    private static async Task<Results<Ok<ResetPasswordResultDto>, ProblemHttpResult>> ResetPasswordAsync(
        int employeeId, IEmployeeLoginActivityService service, CancellationToken ct) =>
        (await service.ResetPasswordAsync(employeeId, ct)).ToOk();

    private static Ok<IReadOnlyList<LoginActivityTypeOption>> GetActivityTypes(IEmployeeLoginActivityService service) =>
        TypedResults.Ok(service.GetActivityTypes());
}
