using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.Employees;

/// <summary>
/// Employee Sales Quota (legacy menu "EmpSalesCommission", "Employee Sales Commission Setup"): pick an employee, then keep
/// its Sales Commission Payable indicator, its quota amounts by effective date and its quota percentages. One Save writes
/// everything, like the legacy form. Not a setup table: hand-written endpoints.
/// </summary>
internal sealed class EmployeeSalesQuotaEndpoints : IEndpointGroup
{
    private const string Menu = LegacyMenus.EmployeeSalesQuota;

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/employee-sales-quota")
            .WithTags("Employee Sales Quota")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("employees/search", SearchAsync)
            .WithName("SearchEmployeeSalesQuotaEmployees")
            .WithSummary("Employees whose last name starts with the text (at most 200).")
            .RequirePermission(Menu, PermissionLevel.View);

        group.MapGet("employees/{employeeId:int}", GetAsync)
            .WithName("GetEmployeeSalesQuota")
            .WithSummary("The employee, its Sales Commission Payable indicator, its quota amounts and its quota percentages.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();

        group.MapPut("employees/{employeeId:int}", SaveAsync)
            .WithName("SaveEmployeeSalesQuota")
            .WithSummary("Save the indicator and every row of both grids (changed and new rows are written). Send the row versions you read.")
            .RequirePermission(Menu, PermissionLevel.Update)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("lookups/default-percentages", GetDefaultPercentagesAsync)
            .WithName("GetEmployeeSalesQuotaDefaultPercentages")
            .WithSummary("The default quota percentages (employee 0) that the percentages Add copies, dated the first day of the current month.")
            .RequirePermission(Menu, PermissionLevel.View);
    }

    private static async Task<Ok<IReadOnlyList<EmployeeSearchResult>>> SearchAsync(string? lastName, IEmployeeSalesQuotaService service, CancellationToken ct) =>
        TypedResults.Ok(await service.SearchByLastNameAsync(lastName, ct));

    private static async Task<Results<Ok<EmployeeSalesQuotaDto>, ProblemHttpResult>> GetAsync(
        int employeeId, IEmployeeSalesQuotaService service, CancellationToken ct) =>
        (await service.GetAsync(employeeId, ct)).ToOk();

    private static async Task<Results<Ok<EmployeeSalesQuotaDto>, ProblemHttpResult>> SaveAsync(
        int employeeId, SaveEmployeeSalesQuotaRequest request, IEmployeeSalesQuotaService service, CancellationToken ct) =>
        (await service.SaveAsync(employeeId, request, ct)).ToOk();

    private static async Task<Ok<IReadOnlyList<DefaultQuotaPercentageDto>>> GetDefaultPercentagesAsync(IEmployeeSalesQuotaService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetDefaultPercentagesAsync(ct));
}
