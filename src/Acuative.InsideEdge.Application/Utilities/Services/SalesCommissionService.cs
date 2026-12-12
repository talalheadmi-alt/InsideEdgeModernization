using System.Globalization;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Persistence;
using Acuative.InsideEdge.Application.Utilities.Contracts;
using Acuative.InsideEdge.Application.Utilities.Persistence;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Results;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.Application.Utilities.Services;

/// <summary>
/// Calculate Sales Commission (legacy Sales Commission\UtilSalesCommission.cs and SalesCommissionComponent).
/// Run calculates every month from the chosen one to the first open period's month (12 when that is in a later year)
/// for one employee or all (0), then shows usp_SalesCommission_GetCommission for those months. Per employee and month
/// (legacy ProcessEmpCommission): product, SmartNet, labor and maintenance invoicing minus the month's credits give the
/// quota value (product sales retire quota by the margin's quota_prod_margin_pct); attainment of the year's quota
/// through the employee's percentage bands gives the year-to-date commission, less what earlier months earned.
/// A user with View permission only works on his own commission (legacy FormMode "V").
/// </summary>
public sealed class SalesCommissionService(
    ISalesCommissionQueries queries,
    ISalesCommissionStore store,
    IEmployeeSearchQueries employeeSearch,
    IPermissionService permissions,
    ICurrentUser currentUser,
    IOptions<UtilityOptions> options,
    ILogger<SalesCommissionService> logger) : ISalesCommissionService
{
    public const string EmployeeField = "employeeId";
    public const string PeriodField = "period";

    public async Task<IReadOnlyList<EmployeeSearchResult>> SearchEmployeesAsync(string? lastName, CancellationToken ct = default) =>
        string.IsNullOrWhiteSpace(lastName) ? [] : await employeeSearch.SearchByLastNameAsync(lastName.Trim(), ct);

    public async Task<Result<CommissionEmployeeDto>> GetEmployeeAsync(int employeeId, CancellationToken ct = default)
    {
        var errors = new FieldErrors();
        var employee = await CheckEmployeeAsync(employeeId, errors, ct);
        return errors.ToError() is { } invalid ? invalid : employee!;
    }

    public async Task<Result<CommissionRangeDto>> GetRangeAsync(int year, int month, CancellationToken ct = default)
    {
        var errors = new FieldErrors();
        CheckPeriod(year, month, errors);
        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        if (await RangeAsync(year, month, ct) is { } range)
        {
            return range;
        }

        errors.Add(PeriodField, ErrorMessages.UtilityCommissionNoOpenPeriod);
        return errors.ToError()!;
    }

    public async Task<Result<RunCommissionResult>> RunAsync(RunCommissionRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var employeeId = request.EmployeeId ?? 0;
        if (await permissions.GetFormLevelAsync(userId, LegacyMenus.UtilitySalesCommission, ct) != PermissionLevel.Update)
        {
            employeeId = userId;
        }

        var errors = new FieldErrors();
        if (employeeId != 0)
        {
            await CheckEmployeeAsync(employeeId, errors, ct);
        }

        CheckPeriod(request.Year, request.Month, errors);
        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        var range = await RangeAsync(request.Year, request.Month, ct);
        if (range is null)
        {
            errors.Add(PeriodField, ErrorMessages.UtilityCommissionNoOpenPeriod);
            return errors.ToError()!;
        }

        var skipped = new SortedSet<int>();
        for (var month = range.FromMonth; month <= range.ToMonth; month++)
        {
            await ProcessMonthAsync(employeeId, range.Year, month, userId, skipped, ct);
        }

        var rows = range.ToMonth >= range.FromMonth
            ? await queries.GetCommissionAsync(employeeId, range.Year, range.FromMonth, range.ToMonth, ct)
            : [];
        return new RunCommissionResult(range, rows, skipped.ToList());
    }

    /// <summary>
    /// Legacy CalSalesComm: the year-to-date attainment percentage (rounded to 2) walks down the bands from the one it
    /// falls in, each band paying its dollars per point above its minimum; the result less earlier months' commission.
    /// </summary>
    public static decimal CalculateCommission(
        decimal quotaValue, decimal quotaAmount, decimal quotaBefore, decimal commissionBefore, IReadOnlyList<QuotaPercentageBand> bands)
    {
        ArgumentNullException.ThrowIfNull(bands);
        var attained = quotaValue;
        if (quotaAmount != decimal.Zero)
        {
            attained = Math.Round((attained + quotaBefore) / quotaAmount * 100, 2);
        }

        var earned = 0m;
        var index = -1;
        for (var i = 0; i < bands.Count; i++)
        {
            if (attained > bands[i].Minimum && attained <= bands[i].Maximum)
            {
                index = i;
                break;
            }
        }

        for (var i = index; i >= 0; i--)
        {
            earned = Math.Round(earned + ((attained - bands[i].Minimum) * bands[i].DollarsPerPoint), 2);
            attained = bands[i].Minimum;
        }

        return Math.Round(earned, 2) - commissionBefore;
    }

    /// <summary>Legacy GetProdQuotaRetirementMultiplier: the row of the whole margin, or the lowest/highest row outside them.</summary>
    public static decimal RetirementMultiplier(decimal margin, ProductMarginRetirement? row)
    {
        if (row is null)
        {
            return 0m;
        }

        var whole = Math.Floor(margin);
        if (whole < row.LowMargin)
        {
            return row.LowRetirement / 100;
        }

        return whole > row.HighMargin ? row.HighRetirement / 100 : row.QuotaRetirement / 100;
    }

    private async Task ProcessMonthAsync(int employeeId, int year, int month, int userId, SortedSet<int> skipped, CancellationToken ct)
    {
        var (summaries, employeeIds) = await queries.GetSummariesAsync(employeeId, year, month, ct);
        foreach (var id in employeeIds)
        {
            var summary = summaries.FirstOrDefault(s => s.EmployeeId == id);
            if (summary is not null && !await ProcessEmployeeAsync(summary, year, month, userId, ct))
            {
                skipped.Add(id);
            }
        }
    }

    /// <summary>Legacy ProcessEmpCommission; false when the employee has no quota for the month.</summary>
    private async Task<bool> ProcessEmployeeAsync(CommissionSummary summary, int year, int month, int userId, CancellationToken ct)
    {
        var id = summary.EmployeeId;
        var quotaAmount = await queries.GetQuotaAmountAsync(id, new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Unspecified), ct);
        if (quotaAmount <= 0)
        {
            // Legacy emailed template SALES_COMM_QUOTA_NOT_SETUP here; the template is not in the email table.
            logger.LogWarning("Sales commission: employee {EmployeeId} has no quota for {Month}/{Year}; skipped.", id, month, year);
            return false;
        }

        var (commissionBefore, quotaBefore) = await queries.GetEarnedBeforeAsync(id, year, month, ct);
        var credits = await queries.GetCreditsAsync(id, year, month, ct) ?? new CommissionCredits(0, 0, 0, 0, 0, 0, 0, 0);

        var productSale = summary.ProductInvoicing - credits.ProductRevenue;
        var productCost = summary.UnitCost - credits.ProductCost;
        var smartNetSale = summary.SmartNetInvoicing - credits.SmartNetRevenue;
        var smartNetCost = summary.SmartNetCost - credits.SmartNetCost;
        var productQuota = await ProductQuotaAsync(productSale + smartNetSale, productCost + smartNetCost, ct);
        var laborQuota = summary.LaborInvoicing - credits.ServiceRevenue - credits.EngineeringRevenue;
        var maintenanceQuota = summary.MaintenanceContractInvoicing + summary.RentalInvoicing - credits.MaintenanceRevenue - credits.RentalRevenue;
        var quotaValue = laborQuota + maintenanceQuota + productQuota;

        var bands = await queries.GetQuotaPercentagesAsync(id, ct);
        var commission = Math.Round(CalculateCommission(quotaValue, quotaAmount, quotaBefore, commissionBefore, bands), 2);
        await store.SaveAsync(
            new CommissionValues(id, year, month, productSale, productQuota, laborQuota, maintenanceQuota, commission, smartNetSale, smartNetCost, productCost),
            userId,
            ct);
        return true;
    }

    /// <summary>Legacy GetProductQuota: net product sales times the retirement multiplier of the margin.</summary>
    private async Task<decimal> ProductQuotaAsync(decimal netSale, decimal netCost, CancellationToken ct)
    {
        if (netSale == 0)
        {
            return 0m;
        }

        var margin = (1 - (netCost / netSale)) * 100;
        return netSale * RetirementMultiplier(margin, await queries.GetProductMarginRetirementAsync(Math.Floor(margin), ct));
    }

    private async Task<CommissionRangeDto?> RangeAsync(int year, int month, CancellationToken ct)
    {
        var open = await queries.GetFirstOpenPeriodAsync(ct);
        if (open is null)
        {
            return null;
        }

        var toMonth = open.Year == year ? open.Month : open.Year > year ? 12 : 0;
        return new CommissionRangeDto(year, month, toMonth);
    }

    private async Task<CommissionEmployeeDto?> CheckEmployeeAsync(int employeeId, FieldErrors errors, CancellationToken ct)
    {
        var employee = employeeId > 0 ? await queries.FindEmployeeAsync(employeeId, ct) : null;
        if (employee is null)
        {
            errors.Add(EmployeeField, ErrorMessages.UtilityCommissionInvalidEmployee);
        }
        else if (employee.CommissionPayableIndicator is null || employee.CommissionPayableIndicator == "N")
        {
            errors.Add(EmployeeField, ErrorMessages.UtilityCommissionNotEligible);
        }

        return employee;
    }

    private void CheckPeriod(int year, int month, FieldErrors errors)
    {
        if (year <= 0 || month is < 1 or > 12)
        {
            errors.Add(PeriodField, ErrorMessages.UtilityCommissionSelectPeriod);
            return;
        }

        var minimum = options.Value.SalesCommissionMinimumYear;
        if (minimum > 0 && year < minimum)
        {
            errors.Add(PeriodField, string.Format(CultureInfo.CurrentCulture, ErrorMessages.UtilityCommissionInvalidYear, minimum));
        }
    }
}
