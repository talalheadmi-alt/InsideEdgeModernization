using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Utilities.Contracts;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Utilities.Services;

/// <summary>Calculate Sales Commission (legacy menu "UtilSalesCommission").</summary>
public interface ISalesCommissionService
{
    /// <summary>Employees whose last name starts with the text (legacy "Employee LName" search; at most 200).</summary>
    Task<IReadOnlyList<EmployeeSearchResult>> SearchEmployeesAsync(string? lastName, CancellationToken ct = default);

    /// <summary>The employee (legacy GetEmpNameType); not found (4515) or not eligible (4503) is a validation error.</summary>
    Task<Result<CommissionEmployeeDto>> GetEmployeeAsync(int employeeId, CancellationToken ct = default);

    /// <summary>The months Run will calculate (the legacy confirmation 4500).</summary>
    Task<Result<CommissionRangeDto>> GetRangeAsync(int year, int month, CancellationToken ct = default);

    Task<Result<RunCommissionResult>> RunAsync(RunCommissionRequest request, CancellationToken ct = default);
}
