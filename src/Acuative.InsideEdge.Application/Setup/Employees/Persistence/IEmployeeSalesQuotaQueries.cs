using Acuative.InsideEdge.Application.Setup.Employees.Contracts;

namespace Acuative.InsideEdge.Application.Setup.Employees.Persistence;

/// <summary>The values of a quota percentage row to insert.</summary>
public sealed record SalesQuotaPercentageValues(
    decimal MinimumPercentage,
    decimal MaximumPercentage,
    decimal DollarsPerPercentagePoint,
    DateTime EffectiveDate);

/// <summary>Read-only queries of the Employee Sales Quota screen (legacy EmployeeComponent STR_GETEMPLOYEEBYID_SQL, STR_GET_EMPQUOTA, STR_GET_QUOTA_PERCENTAGE).</summary>
public interface IEmployeeSalesQuotaQueries
{
    /// <summary>
    /// The employee with its employee type, or null. Like the legacy query (inner joins of emp_emp_type and emp_type), an
    /// employee without an employee type is not found.
    /// </summary>
    Task<SalesQuotaEmployeeDto?> FindEmployeeAsync(int employeeId, CancellationToken ct = default);

    /// <summary>The quota rows of the employee by effective date.</summary>
    Task<IReadOnlyList<SalesQuotaRowDto>> GetQuotasAsync(int employeeId, CancellationToken ct = default);

    /// <summary>The quota percentage rows of the employee by minimum, maximum and dollars per point (employee 0 holds the defaults).</summary>
    Task<IReadOnlyList<QuotaPercentageRowDto>> GetPercentagesAsync(int employeeId, CancellationToken ct = default);
}

/// <summary>
/// Writes of the Employee Sales Quota screen: the statements of the legacy usp_Update_EmpSalesCommissionPayable,
/// usp_UpdateEmpSalesComm and usp_UpdateEmpQuotaAmt (a changed row is deleted and inserted again), with the row version
/// matched on every update and delete.
/// </summary>
public interface IEmployeeSalesQuotaStore
{
    /// <summary>Sets employee.comm_payable_ind when its curr_timestamp still matches; throws ConcurrencyConflictException otherwise.</summary>
    Task UpdateCommissionPayableAsync(int employeeId, string indicator, byte[] rowVersion, int userId, CancellationToken ct = default);

    /// <summary>Deletes the quota row when its curr_timestamp still matches; throws ConcurrencyConflictException otherwise.</summary>
    Task DeleteQuotaAsync(int employeeId, DateTime effectiveDate, byte[] rowVersion, CancellationToken ct = default);

    /// <summary>Inserts a quota row (the multiplier columns take their defaults, as with the legacy procedure).</summary>
    Task InsertQuotaAsync(int employeeId, DateTime effectiveDate, decimal quotaAmount, int userId, CancellationToken ct = default);

    /// <summary>Deletes the quota percentage row when its curr_timestamp still matches; throws ConcurrencyConflictException otherwise.</summary>
    Task DeletePercentageAsync(int employeeId, QuotaPercentageKey key, byte[] rowVersion, CancellationToken ct = default);

    Task InsertPercentageAsync(int employeeId, SalesQuotaPercentageValues values, int userId, CancellationToken ct = default);
}
