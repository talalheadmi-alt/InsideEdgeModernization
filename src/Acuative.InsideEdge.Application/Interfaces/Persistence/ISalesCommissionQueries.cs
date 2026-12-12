using Acuative.InsideEdge.Application.Utilities.Contracts;

namespace Acuative.InsideEdge.Application.Interfaces.Persistence;

/// <summary>One summary row of usp_sales_commission_2013 @parm = 'S' (the invoicing of one employee for the month).</summary>
public sealed record CommissionSummary(
    int EmployeeId,
    decimal ProductInvoicing,
    decimal UnitCost,
    decimal SmartNetInvoicing,
    decimal SmartNetCost,
    decimal LaborInvoicing,
    decimal MaintenanceContractInvoicing,
    decimal RentalInvoicing);

/// <summary>The month's totals of usp_SalesCommission_getTotalCredits.</summary>
public sealed record CommissionCredits(
    decimal ProductRevenue,
    decimal ProductCost,
    decimal SmartNetRevenue,
    decimal SmartNetCost,
    decimal ServiceRevenue,
    decimal EngineeringRevenue,
    decimal MaintenanceRevenue,
    decimal RentalRevenue);

/// <summary>The quota_prod_margin_pct row of the margin, and the lowest and highest rows (legacy GetProdQuotaRetirementMultiplier).</summary>
public sealed record ProductMarginRetirement(decimal QuotaRetirement, decimal LowMargin, decimal LowRetirement, decimal HighMargin, decimal HighRetirement);

/// <summary>A row of v_emp_quota_percentages: commission dollars per quota point between two attainment percentages.</summary>
public sealed record QuotaPercentageBand(decimal Minimum, decimal Maximum, decimal DollarsPerPoint);

/// <summary>The values usp_sales_commission_save writes to emp_quota_comp.</summary>
public sealed record CommissionValues(
    int EmployeeId,
    int Year,
    int Month,
    decimal ProductRevenue,
    decimal ProductQuota,
    decimal ServiceRevenue,
    decimal ContractRevenue,
    decimal Commission,
    decimal SmartNetRevenue,
    decimal SmartNetCost,
    decimal ProductCost);

/// <summary>Read-only queries of the Calculate Sales Commission screen (legacy SalesCommissionComponent and EmployeeComponent.GetEmpNameType).</summary>
public interface ISalesCommissionQueries
{
    /// <summary>The employee with an employee type, or null (legacy GetEmpNameType: inner join of emp_emp_type).</summary>
    Task<CommissionEmployeeDto?> FindEmployeeAsync(int employeeId, CancellationToken ct = default);

    /// <summary>The first open period (period.closed_ind = 'N' by year and month), or null.</summary>
    Task<CommissionPeriodDto?> GetFirstOpenPeriodAsync(CancellationToken ct = default);

    /// <summary>usp_sales_commission_2013 for one month: the summary rows and the employees to process (0 = all).</summary>
    Task<(IReadOnlyList<CommissionSummary> Summaries, IReadOnlyList<int> EmployeeIds)> GetSummariesAsync(
        int employeeId, int year, int month, CancellationToken ct = default);

    /// <summary>The quota amount effective on the date (v_emp_quota_setup), rounded to cents; 0 without one.</summary>
    Task<decimal> GetQuotaAmountAsync(int employeeId, DateTime effectiveDate, CancellationToken ct = default);

    /// <summary>Commission earned and quota attained in the year before the month (emp_quota_comp).</summary>
    Task<(decimal Commission, decimal QuotaAttained)> GetEarnedBeforeAsync(int employeeId, int year, int month, CancellationToken ct = default);

    Task<CommissionCredits?> GetCreditsAsync(int employeeId, int year, int month, CancellationToken ct = default);

    /// <summary>Null when quota_prod_margin_pct is empty.</summary>
    Task<ProductMarginRetirement?> GetProductMarginRetirementAsync(decimal margin, CancellationToken ct = default);

    /// <summary>The employee's bands ordered by minimum and maximum.</summary>
    Task<IReadOnlyList<QuotaPercentageBand>> GetQuotaPercentagesAsync(int employeeId, CancellationToken ct = default);

    /// <summary>usp_SalesCommission_GetCommission (0 = every employee).</summary>
    Task<IReadOnlyList<CommissionRowDto>> GetCommissionAsync(int employeeId, int year, int fromMonth, int toMonth, CancellationToken ct = default);
}

/// <summary>Writes of the Calculate Sales Commission screen: usp_sales_commission_save (insert or update of emp_quota_comp).</summary>
public interface ISalesCommissionStore
{
    Task SaveAsync(CommissionValues values, int userId, CancellationToken ct = default);
}
