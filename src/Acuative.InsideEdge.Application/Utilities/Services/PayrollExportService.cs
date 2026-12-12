using System.Globalization;
using System.Text;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Utilities.Contracts;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Utilities.Services;

/// <summary>
/// Payroll Export (legacy Payroll\PayrollExport.cs). The period combo's value is the period End Date, passed to the
/// export procedures as @payroll_dt (they read that week and the week before). "Export Payroll File" builds the ADP file
/// EPIQG6{payroll number, two digits}.csv of the locked payroll with the legacy header, codes and blank zero values; the
/// browser downloads it instead of the legacy write to the "Payroll File Directory".
/// </summary>
public sealed class PayrollExportService(IPayrollExportQueries queries) : IPayrollExportService
{
    public const string PayrollDateField = "payrollDate";

    /// <summary>The legacy header line (one "Code,Amount" pair per pay type, in the order of the data columns).</summary>
    public const string FileHeader =
        "Co Code,Batch ID,File #,Reg Hours,O/T Hours," +
        "Hours 3 Code,Hours 3 Amount," +
        "Hours 3 Code,Hours 3 Amount," +
        "Hours 3 Code,Hours 3 Amount," +
        "Hours 3 Code,Hours 3 Amount," +
        "Hours 3 Code,Hours 3 Amount," +
        "Hours 3 Code,Hours 3 Amount," +
        "Hours 3 Code,Hours 3 Amount," +
        "Hours 4 Code,Hours 4 Amount," +
        "Hours 4 Code,Hours 4 Amount," +
        "Adjust Ded Code,Adjust Ded Amount," +
        "Adjust Ded Code,Adjust Ded Amount," +
        "Earnings 3 Code,Earnings 3 Amount,";

    public async Task<IReadOnlyList<int>> GetYearsAsync(CancellationToken ct = default) =>
        (await queries.GetPeriodsAsync(null, ct)).Select(p => p.W2Year).Distinct().ToList();

    public Task<IReadOnlyList<PayrollPeriodDto>> GetPeriodsAsync(int? year, CancellationToken ct = default) =>
        queries.GetPeriodsAsync(year is > 0 ? year : null, ct);

    public async Task<PayrollExportDataDto> GetDataAsync(DateTime payrollDate, CancellationToken ct = default) =>
        new(await queries.GetLockedAsync(payrollDate.Date, ct), await queries.GetNotLockedAsync(payrollDate.Date, ct));

    public async Task<Result<PayrollFileDto>> BuildFileAsync(DateTime payrollDate, CancellationToken ct = default)
    {
        var date = payrollDate.Date;
        IReadOnlyList<PayrollRowDto> rows = date == DateTime.MinValue.Date ? [] : await queries.GetLockedAsync(date, ct);
        var period = (await queries.GetPeriodsAsync(null, ct)).FirstOrDefault(p => p.EndDate.Date == date);
        if (rows.Count == 0 || period is null)
        {
            var errors = new FieldErrors();
            errors.Add(PayrollDateField, ErrorMessages.UtilityPayrollNoData);
            return errors.ToError()!;
        }

        var week = period.PayrollNumber.ToString(CultureInfo.InvariantCulture).PadLeft(2, '0');
        return new PayrollFileDto($"EPIQG6{week}.csv", BuildFile(week, rows));
    }

    /// <summary>The legacy ExportData lines (CRLF, as StreamWriter.WriteLine wrote them).</summary>
    public static string BuildFile(string week, IEnumerable<PayrollRowDto> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        var file = new StringBuilder();
        file.Append(FileHeader).Append("\r\n");
        foreach (var row in rows)
        {
            string[] values =
            [
                "QG6",
                "Batch" + week,
                row.PayrollNumber ?? string.Empty,
                Amount(row.StraightTimeHours),
                Amount(row.OvertimeHours),
                Code(row.TravelHours, "11"), Amount(row.TravelHours),
                Code(row.IdleHours, "Y"), Amount(row.IdleHours),
                Code(row.HolidayHours, "H"), Amount(row.HolidayHours),
                Code(row.PaidTimeOffHours, "L"), Amount(row.PaidTimeOffHours),
                Code(row.CalloutHours, "60"), Amount(row.CalloutHours),
                Code(row.OnCallHours, "63"), Amount(row.OnCallHours),
                Code(row.DoubleTimeHours, "DT"), Amount(row.DoubleTimeHours),
                Code(row.JuryDutyHours, "J"), Amount(row.JuryDutyHours),
                Code(row.BereavementHours, "D"), Amount(row.BereavementHours),
                Code(row.ExpensesApprovedAmount, "J"), Amount(0 - row.ExpensesApprovedAmount),
                Code(row.OvernightAmount, "1"), Amount(0 - row.OvernightAmount),
                Code(row.CarAllowanceAmount, "C"), Amount(row.CarAllowanceAmount),
            ];
            file.Append(string.Join(',', values)).Append("\r\n");
        }

        return file.ToString();
    }

    /// <summary>Legacy CheckZero(decimal): blank for zero.</summary>
    private static string Amount(decimal value) => value == 0 ? string.Empty : value.ToString(CultureInfo.InvariantCulture);

    /// <summary>Legacy CheckZero(decimal, code): the pay code only when there is an amount.</summary>
    private static string Code(decimal value, string code) => value == 0 ? string.Empty : code;
}
