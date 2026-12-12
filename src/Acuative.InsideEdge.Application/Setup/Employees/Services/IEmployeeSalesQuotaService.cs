using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Employees.Services;

/// <summary>Employee Sales Quota (legacy menu "EmpSalesCommission"): the sales commission setup of one employee.</summary>
public interface IEmployeeSalesQuotaService
{
    /// <summary>Employees whose last name starts with the text (the legacy "Employee Last Name" search).</summary>
    Task<IReadOnlyList<EmployeeSearchResult>> SearchByLastNameAsync(string? lastName, CancellationToken ct = default);

    /// <summary>The screen of the employee; a validation error (legacy message 230) for an unknown employee.</summary>
    Task<Result<EmployeeSalesQuotaDto>> GetAsync(int employeeId, CancellationToken ct = default);

    /// <summary>The default quota percentages that the percentages "Add" copies, dated the first day of the current month.</summary>
    Task<IReadOnlyList<DefaultQuotaPercentageDto>> GetDefaultPercentagesAsync(CancellationToken ct = default);

    /// <summary>The legacy Save: the indicator and the changed or new rows of both grids in one transaction. Returns the screen as saved.</summary>
    Task<Result<EmployeeSalesQuotaDto>> SaveAsync(int employeeId, SaveEmployeeSalesQuotaRequest request, CancellationToken ct = default);
}
