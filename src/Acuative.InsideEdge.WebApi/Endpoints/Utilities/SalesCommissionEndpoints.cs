using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Utilities.Contracts;
using Acuative.InsideEdge.Application.Utilities.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Utilities;

/// <summary>Calculate Sales Commission (legacy menu "UtilSalesCommission").</summary>
internal sealed class SalesCommissionEndpoints : IEndpointGroup
{
    private const string Menu = LegacyMenus.UtilitySalesCommission;

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/utilities/sales-commission")
            .WithTags("Utilities")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("employees/search", SearchEmployeesAsync)
            .WithName("SearchSalesCommissionEmployees")
            .WithSummary("Employees whose last name starts with ?lastName= (at most 200), active or not.")
            .RequirePermission(Menu, PermissionLevel.View);

        group.MapGet("employees/{employeeId:int}", GetEmployeeAsync)
            .WithName("GetSalesCommissionEmployee")
            .WithSummary("The employee's name and type; a validation problem when not found or not eligible for commission.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapGet("range", GetRangeAsync)
            .WithName("GetSalesCommissionRange")
            .WithSummary("The months Run will calculate for ?year=&month= (to the first open period).")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();

        // Legacy V mode could run the user's own commission: View is enough, the service limits it to the user.
        group.MapPost("run", RunAsync)
            .WithName("RunSalesCommission")
            .WithSummary("Calculate and save the sales commission of the months, then return it. employeeId 0 or null: all employees.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();
    }

    private static async Task<Ok<IReadOnlyList<EmployeeSearchResult>>> SearchEmployeesAsync(string? lastName, ISalesCommissionService service, CancellationToken ct) =>
        TypedResults.Ok(await service.SearchEmployeesAsync(lastName, ct));

    private static async Task<Results<Ok<CommissionEmployeeDto>, ProblemHttpResult>> GetEmployeeAsync(
        int employeeId, ISalesCommissionService service, CancellationToken ct) =>
        (await service.GetEmployeeAsync(employeeId, ct)).ToOk();

    private static async Task<Results<Ok<CommissionRangeDto>, ProblemHttpResult>> GetRangeAsync(
        int year, int month, ISalesCommissionService service, CancellationToken ct) =>
        (await service.GetRangeAsync(year, month, ct)).ToOk();

    private static async Task<Results<Ok<RunCommissionResult>, ProblemHttpResult>> RunAsync(
        RunCommissionRequest request, ISalesCommissionService service, CancellationToken ct) =>
        (await service.RunAsync(request, ct)).ToOk();
}
