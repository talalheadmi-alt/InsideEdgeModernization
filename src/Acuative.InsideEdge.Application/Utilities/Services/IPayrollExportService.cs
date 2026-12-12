using Acuative.InsideEdge.Application.Utilities.Contracts;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Utilities.Services;

/// <summary>Payroll Export (legacy menu "PayrollExport").</summary>
public interface IPayrollExportService
{
    /// <summary>The W2 years of the payroll schedule, newest first.</summary>
    Task<IReadOnlyList<int>> GetYearsAsync(CancellationToken ct = default);

    Task<IReadOnlyList<PayrollPeriodDto>> GetPeriodsAsync(int? year, CancellationToken ct = default);

    /// <summary>The locked and the not locked payroll of the period that ends on the date.</summary>
    Task<PayrollExportDataDto> GetDataAsync(DateTime payrollDate, CancellationToken ct = default);

    /// <summary>The ADP payroll file EPIQG6{week}.csv of the locked payroll (legacy ExportData).</summary>
    Task<Result<PayrollFileDto>> BuildFileAsync(DateTime payrollDate, CancellationToken ct = default);
}
