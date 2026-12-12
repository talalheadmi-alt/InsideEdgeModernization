using System.Text;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Utilities.Contracts;
using Acuative.InsideEdge.Application.Utilities.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.WebApi.Authorization;
using Acuative.InsideEdge.WebApi.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acuative.InsideEdge.WebApi.Endpoints.Utilities;

/// <summary>Payroll Export (legacy menu "PayrollExport").</summary>
internal sealed class PayrollExportEndpoints : IEndpointGroup
{
    private const string Menu = LegacyMenus.UtilityPayrollExport;

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/utilities/payroll-export")
            .WithTags("Utilities")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("years", GetYearsAsync)
            .WithName("GetPayrollExportYears")
            .WithSummary("The W2 years of the payroll schedule, newest first.")
            .RequirePermission(Menu, PermissionLevel.View);

        group.MapGet("periods", GetPeriodsAsync)
            .WithName("GetPayrollExportPeriods")
            .WithSummary("Payroll schedule periods of the year (?year=), newest pay date first.")
            .RequirePermission(Menu, PermissionLevel.View);

        group.MapGet("data", GetDataAsync)
            .WithName("GetPayrollExportData")
            .WithSummary("The locked and not locked payroll of the period that ends on ?payrollDate=.")
            .RequirePermission(Menu, PermissionLevel.View);

        group.MapGet("file", GetFileAsync)
            .WithName("GetPayrollExportFile")
            .WithSummary("The ADP payroll file EPIQG6{week}.csv of the locked payroll of ?payrollDate=.")
            .RequirePermission(Menu, PermissionLevel.View)
            .ProducesValidationProblem();
    }

    private static async Task<Ok<IReadOnlyList<int>>> GetYearsAsync(IPayrollExportService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetYearsAsync(ct));

    private static async Task<Ok<IReadOnlyList<PayrollPeriodDto>>> GetPeriodsAsync(int? year, IPayrollExportService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetPeriodsAsync(year, ct));

    private static async Task<Ok<PayrollExportDataDto>> GetDataAsync(DateTime payrollDate, IPayrollExportService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetDataAsync(payrollDate, ct));

    private static async Task<Results<FileContentHttpResult, ProblemHttpResult>> GetFileAsync(
        DateTime payrollDate, IPayrollExportService service, CancellationToken ct)
    {
        var result = await service.BuildFileAsync(payrollDate, ct);
        if (result.IsFailure)
        {
            return result.Error.ToProblem();
        }

        return TypedResults.File(Encoding.UTF8.GetBytes(result.Value!.Content), "text/csv", result.Value.FileName);
    }
}
