namespace Acuative.InsideEdge.Application.Setup.Employees.Contracts;

/// <summary>
/// The employee of the Employee Sales Quota screen (legacy STR_GETEMPLOYEEBYID_SQL): name, employee type, active and the
/// Sales Commission Payable indicator of dbo.employee (A Comm on Account, T Comm on Total Account, N Comm not Paid).
/// The last update columns and the row version are those of the employee row, which the indicator is saved on.
/// </summary>
public sealed record SalesQuotaEmployeeDto(
    int EmployeeId,
    string LastName,
    string FirstName,
    string? EmployeeTypeDescription,
    string ActiveIndicator,
    string CommissionPayableIndicator,
    int LastUpdateUserId,
    string? LastUpdateUserName,
    DateTime LastUpdateDate,
    byte[] RowVersion);

/// <summary>One row of dbo.emp_quota_setup: the quota amount of the employee from an effective date (the first day of a month).</summary>
public sealed record SalesQuotaRowDto(
    DateTime EffectiveDate,
    decimal QuotaAmount,
    int LastUpdateUserId,
    DateTime LastUpdateDate,
    byte[] RowVersion);

/// <summary>
/// One row of dbo.emp_quota_percentages: the dollars paid per percentage point of the quota reached between a minimum and
/// a maximum percentage. The minimum, maximum and dollars per point are the key of the row (with the employee).
/// </summary>
public sealed record QuotaPercentageRowDto(
    decimal MinimumPercentage,
    decimal MaximumPercentage,
    decimal DollarsPerPercentagePoint,
    DateTime? EffectiveDate,
    int LastUpdateUserId,
    DateTime LastUpdateDate,
    byte[] RowVersion);

/// <summary>A row of the default quota percentages (the rows of employee 0) that the legacy percentages "Add" copies.</summary>
public sealed record DefaultQuotaPercentageDto(
    decimal MinimumPercentage,
    decimal MaximumPercentage,
    decimal DollarsPerPercentagePoint,
    DateTime EffectiveDate);

/// <summary>
/// The screen of one employee: the employee, its quota amounts by effective date, its quota percentages, and the first day
/// of the current month (the legacy default Effective Date of a new row).
/// </summary>
public sealed record EmployeeSalesQuotaDto(
    SalesQuotaEmployeeDto Employee,
    IReadOnlyList<SalesQuotaRowDto> Quotas,
    IReadOnlyList<QuotaPercentageRowDto> Percentages,
    DateTime CurrentMonthStart);

/// <summary>The key of a quota percentage row as it was read: minimum, maximum and dollars per percentage point.</summary>
public sealed record QuotaPercentageKey(decimal MinimumPercentage, decimal MaximumPercentage, decimal DollarsPerPercentagePoint);

/// <summary>
/// The legacy Save: the Sales Commission Payable indicator and every row of both grids, in grid order. A row read from the
/// database carries its original key and row version; a new row has neither. Saved rows are never deleted.
/// </summary>
public sealed class SaveEmployeeSalesQuotaRequest
{
    /// <summary>A (Comm on Account) or N (Comm not Paid); T (Comm on Total Account) only when it is already stored.</summary>
    public string? CommissionPayableIndicator { get; init; }

    /// <summary>The row version of the employee that was read; required when the indicator changes.</summary>
    public byte[]? EmployeeRowVersion { get; init; }

    public IReadOnlyList<SaveSalesQuotaRowRequest>? Quotas { get; init; }

    public IReadOnlyList<SaveQuotaPercentageRowRequest>? Percentages { get; init; }
}

/// <summary>A row of the quota grid.</summary>
public sealed class SaveSalesQuotaRowRequest
{
    /// <summary>The effective date the row was read with; null for a new row.</summary>
    public DateTime? OriginalEffectiveDate { get; init; }

    /// <summary>The row version that was read; required with an original effective date.</summary>
    public byte[]? RowVersion { get; init; }

    public DateTime? EffectiveDate { get; init; }

    public decimal? QuotaAmount { get; init; }
}

/// <summary>A row of the quota percentages grid.</summary>
public sealed class SaveQuotaPercentageRowRequest
{
    /// <summary>The key the row was read with; null for a new row.</summary>
    public QuotaPercentageKey? Original { get; init; }

    /// <summary>The row version that was read; required with an original key.</summary>
    public byte[]? RowVersion { get; init; }

    public decimal? MinimumPercentage { get; init; }

    public decimal? MaximumPercentage { get; init; }

    public decimal? DollarsPerPercentagePoint { get; init; }

    public DateTime? EffectiveDate { get; init; }
}
