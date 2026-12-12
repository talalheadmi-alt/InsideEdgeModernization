using Acuative.InsideEdge.Application.Utilities.Contracts;

namespace Acuative.InsideEdge.Application.Interfaces.Persistence;

/// <summary>Read-only queries of the Payroll Export screen (legacy SQL_GET_PERIODS, usp_vs_payroll_export and usp_vs_payroll_export_not_locked).</summary>
public interface IPayrollExportQueries
{
    /// <summary>Payroll schedule rows of the W2 year (every year when null), newest pay date first.</summary>
    Task<IReadOnlyList<PayrollPeriodDto>> GetPeriodsAsync(int? year, CancellationToken ct = default);

    Task<IReadOnlyList<PayrollRowDto>> GetLockedAsync(DateTime payrollDate, CancellationToken ct = default);

    Task<IReadOnlyList<PayrollRowDto>> GetNotLockedAsync(DateTime payrollDate, CancellationToken ct = default);
}
