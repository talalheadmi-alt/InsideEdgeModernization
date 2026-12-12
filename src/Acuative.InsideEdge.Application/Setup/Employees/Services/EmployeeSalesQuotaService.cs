using System.Globalization;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Persistence;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Employees.Services;

/// <summary>
/// Employee Sales Quota (legacy Employee\EmpSalesCommission.cs, "Employee Sales Commission Setup", and
/// EmployeeComponent.UpdateEmployeeSalesCommissionSetup). One Save writes, in one transaction: the Sales Commission
/// Payable indicator of the employee (usp_Update_EmpSalesCommissionPayable, only when it changed, matching the employee
/// row version), the changed and new quota percentage rows (usp_UpdateEmpSalesComm) and the changed and new quota rows
/// (usp_UpdateEmpQuotaAmt). A changed row is deleted and inserted again, like the legacy procedures.
/// The legacy rules: every grid cell is required; a quota Effective Date is the first day of a month, in the smalldatetime
/// range, and used once (1029, 1037, 1034); a Quota Amount has at most 11 digits before and 2 after the decimal point
/// (1033); a percentage value at most 8 and 2 (1030 to 1032); the percentage rows share one Effective Date and differ in
/// their key (1038); new percentage rows are only possible while the employee has none (they come from the defaults of
/// employee 0). The grids are read-only for an inactive employee and with Comm not Paid; Comm on Total Account is hidden
/// on the legacy form, so it is kept when stored but cannot be chosen. Saved rows are never deleted.
/// </summary>
public sealed class EmployeeSalesQuotaService(
    IUnitOfWork unitOfWork,
    IEmployeeSalesQuotaQueries queries,
    IEmployeeSalesQuotaStore store,
    IEmployeeSearchQueries employeeSearch,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : IEmployeeSalesQuotaService
{
    /// <summary>Comm on Account.</summary>
    public const string CommissionOnAccount = "A";

    /// <summary>Comm on Total Account (a hidden radio button of the legacy form).</summary>
    public const string CommissionOnTotalAccount = "T";

    /// <summary>Comm not Paid (the default of dbo.employee.comm_payable_ind).</summary>
    public const string CommissionNotPaid = "N";

    /// <summary>The legacy percentages "Add" copies the rows of this employee id (BindPerCentageGird(0)).</summary>
    public const int DefaultPercentagesEmployeeId = 0;

    /// <summary>emp_quota_setup.quota_amt is decimal(13,2): 11 digits before the decimal point.</summary>
    public const int QuotaAmountPrecision = 13;

    /// <summary>The emp_quota_percentages values are decimal(10,2): 8 digits before the decimal point.</summary>
    public const int PercentagePrecision = 10;

    public const int AmountScale = 2;

    public const string EmployeeIdField = "EmployeeId";
    public const string IndicatorField = nameof(SaveEmployeeSalesQuotaRequest.CommissionPayableIndicator);
    public const string QuotasField = nameof(SaveEmployeeSalesQuotaRequest.Quotas);
    public const string PercentagesField = nameof(SaveEmployeeSalesQuotaRequest.Percentages);

    public const string EffectiveDateCaption = "Effective Date";
    public const string QuotaAmountCaption = "Quota Amount";
    public const string MinimumPercentageCaption = "Min Percentage Value";
    public const string MaximumPercentageCaption = "Max Percentage Value";
    public const string DollarsPerPointCaption = "$ Per % Point";

    private const string ActiveYes = "Y";
    private const string DateFormat = "MM/dd/yyyy";

    /// <summary>The smalldatetime range (legacy check of 1037 against 01/01/1900 and 06/06/2079).</summary>
    public static readonly DateTime MinimumDate = new(1900, 1, 1);

    public static readonly DateTime MaximumDate = new(2079, 6, 6);

    public async Task<IReadOnlyList<EmployeeSearchResult>> SearchByLastNameAsync(string? lastName, CancellationToken ct = default) =>
        string.IsNullOrWhiteSpace(lastName) ? [] : await employeeSearch.SearchByLastNameAsync(lastName.Trim(), ct);

    public async Task<Result<EmployeeSalesQuotaDto>> GetAsync(int employeeId, CancellationToken ct = default)
    {
        if (employeeId <= 0)
        {
            return InvalidEmployee();
        }

        var employee = await queries.FindEmployeeAsync(employeeId, ct);
        return employee is null ? InvalidEmployee() : await LoadAsync(employee, ct);
    }

    public async Task<IReadOnlyList<DefaultQuotaPercentageDto>> GetDefaultPercentagesAsync(CancellationToken ct = default)
    {
        var month = CurrentMonthStart();
        return (await queries.GetPercentagesAsync(DefaultPercentagesEmployeeId, ct))
            .Select(row => new DefaultQuotaPercentageDto(row.MinimumPercentage, row.MaximumPercentage, row.DollarsPerPercentagePoint, month))
            .ToList();
    }

    public async Task<Result<EmployeeSalesQuotaDto>> SaveAsync(int employeeId, SaveEmployeeSalesQuotaRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.EmployeeId is not { } userId)
        {
            return AuthErrors.NotAuthenticated;
        }

        if (employeeId <= 0)
        {
            return InvalidEmployee();
        }

        // The legacy cell checks and the mandatory checks of Save, before any database read.
        var errors = new FieldErrors();
        var indicator = request.CommissionPayableIndicator?.Trim().ToUpperInvariant() ?? string.Empty;
        if (indicator is not (CommissionOnAccount or CommissionOnTotalAccount or CommissionNotPaid))
        {
            errors.Add(IndicatorField, ErrorMessages.SalesQuotaIndicatorInvalid);
        }

        var quotas = ParseQuotas(errors, request.Quotas ?? []);
        var percentages = ParsePercentages(errors, request.Percentages ?? []);
        if (errors.ToError() is { } invalid)
        {
            return invalid;
        }

        if (quotas.Any(row => row.OriginalEffectiveDate is not null && row.RowVersion is not { Length: > 0 })
            || percentages.Any(row => row.Original is not null && row.RowVersion is not { Length: > 0 }))
        {
            return GenericErrors.RowVersionRequired;
        }

        var employee = await queries.FindEmployeeAsync(employeeId, ct);
        if (employee is null)
        {
            return InvalidEmployee();
        }

        var indicatorChanged = !string.Equals(indicator, employee.CommissionPayableIndicator, StringComparison.Ordinal);
        if (indicatorChanged && indicator == CommissionOnTotalAccount)
        {
            return ObjectValidator.Field(IndicatorField, ErrorMessages.SalesQuotaIndicatorInvalid);
        }

        var quotaWrites = PlanQuotas(errors, quotas, await queries.GetQuotasAsync(employeeId, ct));
        var percentageWrites = PlanPercentages(errors, percentages, await queries.GetPercentagesAsync(employeeId, ct));
        if (quotaWrites is null || percentageWrites is null)
        {
            return GenericErrors.ConcurrencyConflict;
        }

        if (errors.ToError() is { } duplicate)
        {
            return duplicate;
        }

        var rowChanges = quotaWrites.Count + percentageWrites.Count;
        if (!indicatorChanged && rowChanges == 0)
        {
            return await LoadAsync(employee, ct);
        }

        if (!string.Equals(employee.ActiveIndicator, ActiveYes, StringComparison.OrdinalIgnoreCase))
        {
            return ObjectValidator.Field(string.Empty, ErrorMessages.SalesQuotaEmployeeInactive);
        }

        if (indicator == CommissionNotPaid && rowChanges > 0)
        {
            return ObjectValidator.Field(IndicatorField, ErrorMessages.SalesQuotaNotPaidReadOnly);
        }

        if (indicatorChanged && request.EmployeeRowVersion is not { Length: > 0 })
        {
            return GenericErrors.RowVersionRequired;
        }

        try
        {
            await unitOfWork.ExecuteInTransactionAsync(
                async token =>
                {
                    if (indicatorChanged)
                    {
                        await store.UpdateCommissionPayableAsync(employeeId, indicator, request.EmployeeRowVersion!, userId, token);
                    }

                    // All deletes before the inserts, so rows may swap their keys.
                    foreach (var row in percentageWrites.Where(row => row.Original is not null))
                    {
                        await store.DeletePercentageAsync(employeeId, row.Original!, row.RowVersion!, token);
                    }

                    foreach (var row in percentageWrites)
                    {
                        await store.InsertPercentageAsync(employeeId, row.Values, userId, token);
                    }

                    foreach (var row in quotaWrites.Where(row => row.OriginalEffectiveDate is not null))
                    {
                        await store.DeleteQuotaAsync(employeeId, row.OriginalEffectiveDate!.Value, row.RowVersion!, token);
                    }

                    foreach (var row in quotaWrites)
                    {
                        await store.InsertQuotaAsync(employeeId, row.EffectiveDate, row.QuotaAmount, userId, token);
                    }
                },
                ct: ct);
        }
        catch (ConcurrencyConflictException)
        {
            return GenericErrors.ConcurrencyConflict;
        }
        catch (DuplicateKeyException)
        {
            // Another user saved the same key after the rows were read.
            return GenericErrors.ConcurrencyConflict;
        }
        catch (ReferenceConstraintException)
        {
            return GenericErrors.InvalidReference;
        }

        return await GetAsync(employeeId, ct);
    }

    /// <summary>The first day of the current month: the legacy default Effective Date (server date, day 01).</summary>
    public DateTime CurrentMonthStart()
    {
        var today = timeProvider.GetLocalNow();
        return new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Unspecified);
    }

    private async Task<EmployeeSalesQuotaDto> LoadAsync(SalesQuotaEmployeeDto employee, CancellationToken ct) =>
        new(
            employee,
            await queries.GetQuotasAsync(employee.EmployeeId, ct),
            await queries.GetPercentagesAsync(employee.EmployeeId, ct),
            CurrentMonthStart());

    private static Error InvalidEmployee() => ObjectValidator.Field(EmployeeIdField, ErrorMessages.SalesQuotaEmployeeInvalid);

    /// <summary>Legacy ValidteEmpQuota and dgEmpQuota_CellEndEdit.</summary>
    private static List<QuotaRow> ParseQuotas(FieldErrors errors, IReadOnlyList<SaveSalesQuotaRowRequest?> rows)
    {
        var parsed = new List<QuotaRow>(rows.Count);
        for (var index = 0; index < rows.Count; index++)
        {
            var row = rows[index] ?? new SaveSalesQuotaRowRequest();
            var number = index + 1;
            var dateField = QuotaField(index, nameof(SaveSalesQuotaRowRequest.EffectiveDate));
            var amountField = QuotaField(index, nameof(SaveSalesQuotaRowRequest.QuotaAmount));

            var date = CheckDate(errors, dateField, row.EffectiveDate, number);
            if (date is { Day: not 1 })
            {
                errors.Add(dateField, Format(ErrorMessages.SalesQuotaEffectiveDateFirstOfMonth, number));
            }

            var amount = CheckAmount(errors, amountField, row.QuotaAmount, number, QuotaAmountCaption, QuotaAmountPrecision, ErrorMessages.SalesQuotaAmountInvalid);
            if (date is { } effectiveDate && amount is { } quotaAmount)
            {
                parsed.Add(new QuotaRow(number, row.OriginalEffectiveDate?.Date, row.RowVersion, effectiveDate, quotaAmount));
            }
        }

        return parsed;
    }

    /// <summary>Legacy ValidatePercentage, dgPercentage_CellEndEdit and dgPercentage_CellValidating.</summary>
    private static List<PercentageRow> ParsePercentages(FieldErrors errors, IReadOnlyList<SaveQuotaPercentageRowRequest?> rows)
    {
        var parsed = new List<PercentageRow>(rows.Count);
        for (var index = 0; index < rows.Count; index++)
        {
            var row = rows[index] ?? new SaveQuotaPercentageRowRequest();
            var number = index + 1;
            var minimum = CheckAmount(
                errors, PercentageField(index, nameof(SaveQuotaPercentageRowRequest.MinimumPercentage)), row.MinimumPercentage, number,
                MinimumPercentageCaption, PercentagePrecision, ErrorMessages.SalesQuotaMinimumPercentageInvalid);
            var maximum = CheckAmount(
                errors, PercentageField(index, nameof(SaveQuotaPercentageRowRequest.MaximumPercentage)), row.MaximumPercentage, number,
                MaximumPercentageCaption, PercentagePrecision, ErrorMessages.SalesQuotaMaximumPercentageInvalid);
            var dollars = CheckAmount(
                errors, PercentageField(index, nameof(SaveQuotaPercentageRowRequest.DollarsPerPercentagePoint)), row.DollarsPerPercentagePoint, number,
                DollarsPerPointCaption, PercentagePrecision, ErrorMessages.SalesQuotaDollarsPerPointInvalid);
            var date = CheckDate(errors, PercentageField(index, nameof(SaveQuotaPercentageRowRequest.EffectiveDate)), row.EffectiveDate, number);
            if (minimum is { } min && maximum is { } max && dollars is { } perPoint && date is { } effectiveDate)
            {
                parsed.Add(new PercentageRow(number, row.Original, row.RowVersion, new SalesQuotaPercentageValues(min, max, perPoint, effectiveDate)));
            }
        }

        return parsed;
    }

    private static DateTime? CheckDate(FieldErrors errors, string field, DateTime? value, int number)
    {
        if (value is not { } entered)
        {
            errors.Add(field, Format(ErrorMessages.SalesQuotaRowRequired, number, EffectiveDateCaption));
            return null;
        }

        var date = entered.Date;
        if (date < MinimumDate || date > MaximumDate)
        {
            errors.Add(field, Format(ErrorMessages.SalesQuotaDateOutOfRange, number, EffectiveDateCaption));
            return null;
        }

        return date;
    }

    private static decimal? CheckAmount(FieldErrors errors, string field, decimal? value, int number, string caption, int precision, string invalidMessage)
    {
        if (value is not { } amount)
        {
            errors.Add(field, Format(ErrorMessages.SalesQuotaRowRequired, number, caption));
            return null;
        }

        if (!DecimalDigits.Fits(amount, precision, AmountScale))
        {
            errors.Add(field, Format(invalidMessage, number));
            return null;
        }

        return amount;
    }

    /// <summary>
    /// The quota rows to write (changed or new). Null when a row the request read was changed or removed by another user.
    /// Adds legacy 1034 for an Effective Date used twice (the request rows and the saved rows the request does not list).
    /// </summary>
    private static List<QuotaRow>? PlanQuotas(FieldErrors errors, IReadOnlyList<QuotaRow> rows, IReadOnlyList<SalesQuotaRowDto> saved)
    {
        var savedByDate = saved.GroupBy(row => row.EffectiveDate.Date).ToDictionary(group => group.Key, group => group.First());
        var referenced = new HashSet<DateTime>();
        var writes = new List<QuotaRow>();
        foreach (var row in rows)
        {
            if (row.OriginalEffectiveDate is not { } original)
            {
                writes.Add(row);
                continue;
            }

            if (!savedByDate.TryGetValue(original, out var savedRow) || !referenced.Add(original)
                || !savedRow.RowVersion.AsSpan().SequenceEqual(row.RowVersion))
            {
                return null;
            }

            if (row.EffectiveDate != original || row.QuotaAmount != savedRow.QuotaAmount)
            {
                writes.Add(row);
            }
        }

        var used = savedByDate.Keys.Where(date => !referenced.Contains(date)).ToHashSet();
        foreach (var row in rows.Where(row => !used.Add(row.EffectiveDate)))
        {
            errors.Add(
                QuotaField(row.Number - 1, nameof(SaveSalesQuotaRowRequest.EffectiveDate)),
                Format(ErrorMessages.SalesQuotaEffectiveDateDuplicate, row.Number, row.EffectiveDate.ToString(DateFormat, CultureInfo.InvariantCulture)));
        }

        return writes;
    }

    /// <summary>
    /// The percentage rows to write (changed or new). Null when a row the request read was changed or removed by another
    /// user. Adds legacy 1038 for a key used twice, the one-date rule, and the rule that new rows need an empty grid.
    /// </summary>
    private static List<PercentageRow>? PlanPercentages(FieldErrors errors, IReadOnlyList<PercentageRow> rows, IReadOnlyList<QuotaPercentageRowDto> saved)
    {
        var savedByKey = saved.GroupBy(KeyOf).ToDictionary(group => group.Key, group => group.First());
        var referenced = new HashSet<QuotaPercentageKey>();
        var writes = new List<PercentageRow>();
        foreach (var row in rows)
        {
            if (row.Original is not { } original)
            {
                if (saved.Count > 0)
                {
                    errors.Add(PercentagesField, ErrorMessages.SalesQuotaPercentagesExist);
                }

                writes.Add(row);
                continue;
            }

            if (!savedByKey.TryGetValue(original, out var savedRow) || !referenced.Add(original)
                || !savedRow.RowVersion.AsSpan().SequenceEqual(row.RowVersion))
            {
                return null;
            }

            if (KeyOf(row.Values) != original || savedRow.EffectiveDate?.Date != row.Values.EffectiveDate)
            {
                writes.Add(row);
            }
        }

        var unlisted = saved.Where(row => !referenced.Contains(KeyOf(row))).ToList();
        var used = unlisted.Select(KeyOf).ToHashSet();
        foreach (var row in rows.Where(row => !used.Add(KeyOf(row.Values))))
        {
            errors.Add(
                PercentageField(row.Number - 1, nameof(SaveQuotaPercentageRowRequest.MinimumPercentage)),
                Format(ErrorMessages.SalesQuotaPercentageDuplicate, row.Number));
        }

        var dates = rows.Select(row => (DateTime?)row.Values.EffectiveDate).Concat(unlisted.Select(row => row.EffectiveDate?.Date)).Distinct().Count();
        if (dates > 1)
        {
            errors.Add(PercentagesField, ErrorMessages.SalesQuotaPercentageDateMismatch);
        }

        return writes;
    }

    private static QuotaPercentageKey KeyOf(QuotaPercentageRowDto row) => new(row.MinimumPercentage, row.MaximumPercentage, row.DollarsPerPercentagePoint);

    private static QuotaPercentageKey KeyOf(SalesQuotaPercentageValues values) => new(values.MinimumPercentage, values.MaximumPercentage, values.DollarsPerPercentagePoint);

    private static string QuotaField(int index, string member) => $"{QuotasField}[{index}].{member}";

    private static string PercentageField(int index, string member) => $"{PercentagesField}[{index}].{member}";

    private static string Format(string message, params object[] arguments) => string.Format(CultureInfo.CurrentCulture, message, arguments);

    private sealed record QuotaRow(int Number, DateTime? OriginalEffectiveDate, byte[]? RowVersion, DateTime EffectiveDate, decimal QuotaAmount);

    private sealed record PercentageRow(int Number, QuotaPercentageKey? Original, byte[]? RowVersion, SalesQuotaPercentageValues Values);
}
