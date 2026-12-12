namespace Acuative.InsideEdge.Application.Utilities.Contracts;

public sealed record PayrollPeriodDto(DateTime PayDate, DateTime StartDate, DateTime EndDate, int PayrollNumber, int W2Year, string? ClosedIndicator);

/// <summary>One employee row of usp_vs_payroll_export / usp_vs_payroll_export_not_locked.</summary>
public sealed record PayrollRowDto(
    int? Zone,
    int EmployeeId,
    string EmployeeName,
    string? PayrollNumber,
    decimal StraightTimeHours,
    decimal TravelHours,
    decimal OvertimeHours,
    decimal DoubleTimeHours,
    decimal IdleHours,
    decimal CalloutHours,
    decimal OnCallHours,
    decimal HolidayHours,
    decimal PaidTimeOffHours,
    decimal BereavementHours,
    decimal JuryDutyHours,
    decimal CarAllowanceAmount,
    decimal OvernightAmount,
    decimal ExpensesApprovedAmount);

public sealed record PayrollExportDataDto(IReadOnlyList<PayrollRowDto> Locked, IReadOnlyList<PayrollRowDto> NotLocked);

public sealed record PayrollFileDto(string FileName, string Content);
