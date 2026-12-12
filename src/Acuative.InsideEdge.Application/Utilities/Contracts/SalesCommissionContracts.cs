namespace Acuative.InsideEdge.Application.Utilities.Contracts;

/// <summary>The legacy GetEmpNameType: "Last, First", the employee type and comm_payable_ind.</summary>
public sealed record CommissionEmployeeDto(int EmployeeId, string Name, string? EmployeeTypeCode, string? CommissionPayableIndicator);

public sealed record CommissionPeriodDto(int Year, int Month);

/// <summary>The months Run calculates: from the chosen month to the first open period month (12 for a past year).</summary>
public sealed record CommissionRangeDto(int Year, int FromMonth, int ToMonth);

/// <summary>Run: EmployeeId null or 0 is All Employees.</summary>
public sealed record RunCommissionRequest(int? EmployeeId, int Year, int Month);

/// <summary>One row of usp_SalesCommission_GetCommission.</summary>
public sealed record CommissionRowDto(
    int EmployeeId,
    string? EmployeeName,
    int Year,
    int Month,
    decimal ProductRevenue,
    decimal ProductQuotaValue,
    decimal ProductCost,
    decimal SmartNetRevenue,
    decimal SmartNetCost,
    decimal ServiceRevenue,
    decimal ContractRevenue,
    decimal CommissionEarned);

public sealed record RunCommissionResult(CommissionRangeDto Range, IReadOnlyList<CommissionRowDto> Rows, IReadOnlyList<int> SkippedEmployees);
