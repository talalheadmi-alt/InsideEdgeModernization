using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Services;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>The legacy rules of Employee\EmpSalesCommission.cs and EmployeeComponent.UpdateEmployeeSalesCommissionSetup.</summary>
public sealed class EmployeeSalesQuotaServiceTests
{
    private const int EmployeeId = 7;
    private const int UserId = 99;
    private static readonly DateTime January = new(2026, 1, 1);
    private static readonly DateTime February = new(2026, 2, 1);
    private static readonly DateTime December = new(2026, 12, 1);

    private readonly FakeSalesQuotaDb _db = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    private EmployeeSalesQuotaService Service(int? userId = UserId) =>
        new(_unitOfWork, _db, _db, _db, new FakeCurrentUser(userId), new FixedTimeProvider(new DateTimeOffset(2026, 12, 15, 10, 0, 0, TimeSpan.Zero)));

    // ---- Reads ----

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public async Task An_invalid_employee_id_is_legacy_message_230_without_a_read(int employeeId)
    {
        var result = await Service().GetAsync(employeeId);

        AssertField(result, EmployeeSalesQuotaService.EmployeeIdField, "Please enter a valid Employee ID.");
        Assert.Equal(0, _db.Reads);
    }

    [Fact]
    public async Task An_unknown_employee_is_legacy_message_230()
    {
        var result = await Service().GetAsync(12345);

        AssertField(result, EmployeeSalesQuotaService.EmployeeIdField, "Please enter a valid Employee ID.");
    }

    [Fact]
    public async Task The_screen_has_the_employee_its_quotas_by_date_its_percentages_and_the_first_day_of_the_month()
    {
        _db.AddEmployee(EmployeeId);
        _db.AddQuota(EmployeeId, February, 2_000_000m);
        _db.AddQuota(EmployeeId, January, 1_000_000m);
        _db.AddQuota(8, January, 5m);
        _db.AddPercentage(EmployeeId, 50.01m, 100m, 1000m, January);
        _db.AddPercentage(EmployeeId, 0m, 50m, 400m, January);

        var result = await Service().GetAsync(EmployeeId);

        Assert.True(result.IsSuccess);
        Assert.Equal("DOE", result.Value.Employee.LastName);
        Assert.Equal([January, February], result.Value.Quotas.Select(q => q.EffectiveDate));
        Assert.Equal([0m, 50.01m], result.Value.Percentages.Select(p => p.MinimumPercentage));
        Assert.Equal(December, result.Value.CurrentMonthStart);
    }

    [Fact]
    public async Task The_default_percentages_are_the_rows_of_employee_0_dated_the_first_day_of_the_month()
    {
        _db.AddPercentage(EmployeeSalesQuotaService.DefaultPercentagesEmployeeId, 0m, 50m, 400m, new DateTime(2005, 1, 1));
        _db.AddPercentage(EmployeeSalesQuotaService.DefaultPercentagesEmployeeId, 120.01m, 9999m, 800m, new DateTime(2005, 1, 1));
        _db.AddPercentage(EmployeeId, 1m, 2m, 3m, January);

        var defaults = await Service().GetDefaultPercentagesAsync();

        Assert.Equal(
            [new DefaultQuotaPercentageDto(0m, 50m, 400m, December), new DefaultQuotaPercentageDto(120.01m, 9999m, 800m, December)],
            defaults);
    }

    [Fact]
    public async Task The_last_name_search_trims_the_text_and_skips_a_blank_one()
    {
        Assert.Empty(await Service().SearchByLastNameAsync("  "));
        Assert.Null(_db.SearchedText);

        var matches = await Service().SearchByLastNameAsync(" do ");

        Assert.Equal("do", _db.SearchedText);
        Assert.Single(matches);
    }

    // ---- Cell and mandatory checks ----

    [Fact]
    public async Task Every_cell_is_checked_before_any_read()
    {
        var request = Request(
            "X",
            quotas:
            [
                New(null, null),
                New(new DateTime(2026, 12, 15), 123_456_789_012m),
                New(new DateTime(2080, 1, 1), 1.234m),
            ],
            percentages: [NewPercentage(null, 123_456_789m, 1.001m, null)]);

        var result = await Service().SaveAsync(EmployeeId, request);

        Assert.False(result.IsSuccess);
        var errors = result.Error.ValidationErrors!;
        Assert.Equal(["Select Comm on Account or Comm not Paid."], errors["CommissionPayableIndicator"]);
        Assert.Equal(["Row 1: Effective Date is required."], errors["Quotas[0].EffectiveDate"]);
        Assert.Equal(["Row 1: Quota Amount is required."], errors["Quotas[0].QuotaAmount"]);
        Assert.Equal(["Row 2: the Effective Date must be the first day of a month."], errors["Quotas[1].EffectiveDate"]);
        Assert.Equal(["Row 2: Quota Amount must be a number with at most 11 digits before and 2 digits after the decimal point."], errors["Quotas[1].QuotaAmount"]);
        Assert.Equal(["Row 3: enter a valid Effective Date from 01/01/1900 to 06/06/2079."], errors["Quotas[2].EffectiveDate"]);
        Assert.Equal(["Row 3: Quota Amount must be a number with at most 11 digits before and 2 digits after the decimal point."], errors["Quotas[2].QuotaAmount"]);
        Assert.Equal(["Row 1: Min Percentage Value is required."], errors["Percentages[0].MinimumPercentage"]);
        Assert.Equal(["Row 1: Max Percentage Value must be a number with at most 8 digits before and 2 digits after the decimal point."], errors["Percentages[0].MaximumPercentage"]);
        Assert.Equal(["Row 1: $ Per % Point must be a number with at most 8 digits before and 2 digits after the decimal point."], errors["Percentages[0].DollarsPerPercentagePoint"]);
        Assert.Equal(["Row 1: Effective Date is required."], errors["Percentages[0].EffectiveDate"]);
        Assert.Equal(0, _db.Reads);
        Assert.Empty(_db.Writes);
    }

    [Fact]
    public async Task The_largest_values_of_the_columns_fit()
    {
        _db.AddEmployee(EmployeeId);

        var result = await Service().SaveAsync(
            EmployeeId,
            Request("A", quotas: [New(December, 99_999_999_999.99m)], percentages: [NewPercentage(-99_999_999.99m, 99_999_999.99m, 0m, December)]));

        Assert.True(result.IsSuccess, result.Error.Message);
        Assert.Contains("insert quota 2026-12-01 99999999999.99 by 99", _db.Writes);
        Assert.Contains("insert percentage -99999999.99-99999999.99-0 2026-12-01 by 99", _db.Writes);
    }

    [Fact]
    public async Task A_saved_row_needs_its_row_version_before_any_read()
    {
        var request = Request("A", quotas: [new SaveSalesQuotaRowRequest { OriginalEffectiveDate = January, EffectiveDate = January, QuotaAmount = 1m }]);

        var result = await Service().SaveAsync(EmployeeId, request);

        Assert.Equal("record.row_version_required", result.Error.Code);
        Assert.Equal(0, _db.Reads);
    }

    [Fact]
    public async Task Saving_needs_a_signed_in_user()
    {
        var result = await Service(userId: null).SaveAsync(EmployeeId, Request("A"));

        Assert.Equal("auth.not_authenticated", result.Error.Code);
    }

    // ---- Quota grid ----

    [Fact]
    public async Task A_new_quota_row_is_inserted_with_the_current_user_and_the_unchanged_rows_are_not_written()
    {
        _db.AddEmployee(EmployeeId);
        var saved = _db.AddQuota(EmployeeId, January, 1_000_000m);

        var result = await Service().SaveAsync(EmployeeId, Request("A", quotas: [Saved(saved), New(December, 3_500_000m)]));

        Assert.True(result.IsSuccess, result.Error.Message);
        Assert.Equal(["insert quota 2026-12-01 3500000 by 99"], _db.Writes);
        Assert.Equal([January, December], result.Value.Quotas.Select(q => q.EffectiveDate));
    }

    [Fact]
    public async Task A_changed_quota_row_is_deleted_and_inserted_again_like_usp_UpdateEmpQuotaAmt()
    {
        _db.AddEmployee(EmployeeId);
        var saved = _db.AddQuota(EmployeeId, January, 1_000_000m);

        var result = await Service().SaveAsync(EmployeeId, Request("A", quotas: [Saved(saved, February, 1_250_000m)]));

        Assert.True(result.IsSuccess, result.Error.Message);
        Assert.Equal(["delete quota 2026-01-01", "insert quota 2026-02-01 1250000 by 99"], _db.Writes);
    }

    [Fact]
    public async Task Nothing_is_written_when_nothing_changed()
    {
        var employee = _db.AddEmployee(EmployeeId);
        var quota = _db.AddQuota(EmployeeId, January, 1_000_000m);
        var percentage = _db.AddPercentage(EmployeeId, 0m, 50m, 400m, January);

        var result = await Service().SaveAsync(EmployeeId, Request("A", employee.RowVersion, [Saved(quota, amount: 1_000_000.00m)], [Saved(percentage)]));

        Assert.True(result.IsSuccess, result.Error.Message);
        Assert.Empty(_db.Writes);
        Assert.Single(result.Value.Quotas);
    }

    [Fact]
    public async Task An_effective_date_used_by_another_row_is_legacy_message_1034()
    {
        _db.AddEmployee(EmployeeId);
        var saved = _db.AddQuota(EmployeeId, January, 1_000_000m);

        var result = await Service().SaveAsync(EmployeeId, Request("A", quotas: [Saved(saved), New(January, 5m)]));

        AssertField(result, "Quotas[1].EffectiveDate", "Row 2: another quota row already has the Effective Date 01/01/2026.");
        Assert.Empty(_db.Writes);
    }

    [Fact]
    public async Task A_new_date_may_not_take_the_date_of_a_saved_row_that_the_request_does_not_list()
    {
        _db.AddEmployee(EmployeeId);
        _db.AddQuota(EmployeeId, January, 1_000_000m);

        var result = await Service().SaveAsync(EmployeeId, Request("A", quotas: [New(January, 5m)]));

        AssertField(result, "Quotas[0].EffectiveDate", "Row 1: another quota row already has the Effective Date 01/01/2026.");
    }

    [Fact]
    public async Task Two_quota_rows_may_swap_their_effective_dates()
    {
        _db.AddEmployee(EmployeeId);
        var first = _db.AddQuota(EmployeeId, January, 1m);
        var second = _db.AddQuota(EmployeeId, February, 2m);

        var result = await Service().SaveAsync(EmployeeId, Request("A", quotas: [Saved(first, February), Saved(second, January)]));

        Assert.True(result.IsSuccess, result.Error.Message);
        Assert.Equal(["delete quota 2026-01-01", "delete quota 2026-02-01", "insert quota 2026-02-01 1 by 99", "insert quota 2026-01-01 2 by 99"], _db.Writes);
    }

    [Fact]
    public async Task A_quota_row_changed_by_another_user_is_a_concurrency_conflict()
    {
        _db.AddEmployee(EmployeeId);
        var saved = _db.AddQuota(EmployeeId, January, 1m);
        var stale = new SaveSalesQuotaRowRequest { OriginalEffectiveDate = January, RowVersion = [9, 9, 9, 9, 9, 9, 9, 9], EffectiveDate = January, QuotaAmount = 2m };

        var result = await Service().SaveAsync(EmployeeId, Request("A", quotas: [stale]));

        Assert.Equal("record.concurrency_conflict", result.Error.Code);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);
        Assert.Empty(_db.Writes);
        Assert.Equal(1m, saved.QuotaAmount);
    }

    [Fact]
    public async Task A_quota_row_removed_by_another_user_is_a_concurrency_conflict()
    {
        _db.AddEmployee(EmployeeId);
        var gone = new SaveSalesQuotaRowRequest { OriginalEffectiveDate = January, RowVersion = [1, 2, 3, 4, 5, 6, 7, 8], EffectiveDate = January, QuotaAmount = 2m };

        var result = await Service().SaveAsync(EmployeeId, Request("A", quotas: [gone]));

        Assert.Equal("record.concurrency_conflict", result.Error.Code);
    }

    // ---- Quota percentages grid ----

    [Fact]
    public async Task The_default_percentages_are_inserted_when_the_employee_has_none()
    {
        _db.AddEmployee(EmployeeId);

        var result = await Service().SaveAsync(
            EmployeeId,
            Request("A", percentages: [NewPercentage(0m, 50m, 400m, December), NewPercentage(50.01m, 100m, 1000m, December)]));

        Assert.True(result.IsSuccess, result.Error.Message);
        Assert.Equal(["insert percentage 0-50-400 2026-12-01 by 99", "insert percentage 50.01-100-1000 2026-12-01 by 99"], _db.Writes);
        Assert.Equal(2, result.Value.Percentages.Count);
    }

    [Fact]
    public async Task New_percentage_rows_need_an_empty_grid()
    {
        _db.AddEmployee(EmployeeId);
        var saved = _db.AddPercentage(EmployeeId, 0m, 50m, 400m, January);

        var result = await Service().SaveAsync(EmployeeId, Request("A", percentages: [Saved(saved), NewPercentage(50.01m, 100m, 1000m, January)]));

        AssertField(result, EmployeeSalesQuotaService.PercentagesField, "This employee already has quota percentages. Change the existing rows instead of adding new ones.");
        Assert.Empty(_db.Writes);
    }

    [Fact]
    public async Task A_percentage_key_used_twice_is_legacy_message_1038()
    {
        _db.AddEmployee(EmployeeId);

        var result = await Service().SaveAsync(
            EmployeeId,
            Request("A", percentages: [NewPercentage(0m, 50m, 400m, December), NewPercentage(0.00m, 50.00m, 400.00m, December)]));

        AssertField(
            result,
            "Percentages[1].MinimumPercentage",
            "Row 2: duplicate data cannot be inserted in the Quota Percentage. Another row has the same Min Percentage Value, Max Percentage Value and $ Per % Point.");
    }

    [Fact]
    public async Task The_percentage_rows_share_one_effective_date()
    {
        _db.AddEmployee(EmployeeId);

        var result = await Service().SaveAsync(
            EmployeeId,
            Request("A", percentages: [NewPercentage(0m, 50m, 400m, December), NewPercentage(50.01m, 100m, 1000m, January)]));

        AssertField(result, EmployeeSalesQuotaService.PercentagesField, "All quota percentage rows must have the same Effective Date.");
    }

    [Fact]
    public async Task A_changed_percentage_row_is_deleted_and_inserted_again_like_usp_UpdateEmpSalesComm()
    {
        _db.AddEmployee(EmployeeId);
        var first = _db.AddPercentage(EmployeeId, 0m, 50m, 400m, January);
        var second = _db.AddPercentage(EmployeeId, 50.01m, 100m, 1000m, January);

        var result = await Service().SaveAsync(EmployeeId, Request("A", percentages: [Saved(first, dollars: 450m), Saved(second)]));

        Assert.True(result.IsSuccess, result.Error.Message);
        Assert.Equal(["delete percentage 0-50-400", "insert percentage 0-50-450 2026-01-01 by 99"], _db.Writes);
    }

    [Fact]
    public async Task A_percentage_row_changed_by_another_user_is_a_concurrency_conflict()
    {
        _db.AddEmployee(EmployeeId);
        var saved = _db.AddPercentage(EmployeeId, 0m, 50m, 400m, January);
        var stale = new SaveQuotaPercentageRowRequest
        {
            Original = new QuotaPercentageKey(0m, 50m, 400m),
            RowVersion = [9, 9, 9, 9, 9, 9, 9, 9],
            MinimumPercentage = 0m,
            MaximumPercentage = 50m,
            DollarsPerPercentagePoint = 500m,
            EffectiveDate = January,
        };

        var result = await Service().SaveAsync(EmployeeId, Request("A", percentages: [stale]));

        Assert.Equal("record.concurrency_conflict", result.Error.Code);
        Assert.Equal(400m, saved.DollarsPerPercentagePoint);
    }

    // ---- Sales Commission Payable ----

    [Fact]
    public async Task Changing_the_indicator_updates_the_employee_with_its_row_version_and_the_current_user()
    {
        var employee = _db.AddEmployee(EmployeeId, indicator: "A");
        var quota = _db.AddQuota(EmployeeId, January, 1m);

        var result = await Service().SaveAsync(EmployeeId, Request("N", employee.RowVersion, [Saved(quota)]));

        Assert.True(result.IsSuccess, result.Error.Message);
        Assert.Equal(["employee 7 N by 99"], _db.Writes);
        Assert.Equal("N", result.Value.Employee.CommissionPayableIndicator);
    }

    [Fact]
    public async Task A_changed_indicator_needs_the_employee_row_version()
    {
        _db.AddEmployee(EmployeeId, indicator: "N");

        var result = await Service().SaveAsync(EmployeeId, Request("A"));

        Assert.Equal("record.row_version_required", result.Error.Code);
        Assert.Empty(_db.Writes);
    }

    [Fact]
    public async Task An_employee_changed_by_another_user_is_a_concurrency_conflict()
    {
        _db.AddEmployee(EmployeeId, indicator: "N");

        var result = await Service().SaveAsync(EmployeeId, Request("A", [1, 1, 1, 1, 1, 1, 1, 1]));

        Assert.Equal("record.concurrency_conflict", result.Error.Code);
        Assert.Empty(_db.Writes);
    }

    [Fact]
    public async Task Comm_not_Paid_keeps_both_grids_read_only_legacy_1036()
    {
        var employee = _db.AddEmployee(EmployeeId, indicator: "A");

        var switching = await Service().SaveAsync(EmployeeId, Request("N", employee.RowVersion, [New(December, 1m)]));
        AssertField(switching, EmployeeSalesQuotaService.IndicatorField,
            "Commission is not paid to this employee (Comm not Paid), so the quota amounts and the percentages cannot be changed.");

        _db.Employees[EmployeeId] = employee with { CommissionPayableIndicator = "N" };
        var notPaid = await Service().SaveAsync(EmployeeId, Request("N", percentages: [NewPercentage(0m, 50m, 400m, December)]));
        Assert.Equal(EmployeeSalesQuotaService.IndicatorField, Assert.Single(notPaid.Error.ValidationErrors!).Key);
        Assert.Empty(_db.Writes);
    }

    [Fact]
    public async Task Comm_on_Total_Account_is_kept_when_stored_but_cannot_be_chosen()
    {
        var employee = _db.AddEmployee(EmployeeId, indicator: "A");

        var chosen = await Service().SaveAsync(EmployeeId, Request("T", employee.RowVersion));
        AssertField(chosen, EmployeeSalesQuotaService.IndicatorField, "Select Comm on Account or Comm not Paid.");

        _db.Employees[EmployeeId] = employee with { CommissionPayableIndicator = "T" };
        var kept = await Service().SaveAsync(EmployeeId, Request("t", quotas: [New(December, 10m)]));
        Assert.True(kept.IsSuccess, kept.Error.Message);
        Assert.Equal(["insert quota 2026-12-01 10 by 99"], _db.Writes);
    }

    [Fact]
    public async Task An_inactive_employee_cannot_be_changed()
    {
        var employee = _db.AddEmployee(EmployeeId, active: "N", indicator: "A");

        var changed = await Service().SaveAsync(EmployeeId, Request("A", quotas: [New(December, 10m)]));
        AssertField(changed, string.Empty, "The employee is not active, so the sales commission setup cannot be changed.");

        var unchanged = await Service().SaveAsync(EmployeeId, Request("A", employee.RowVersion));
        Assert.True(unchanged.IsSuccess);
        Assert.Empty(_db.Writes);
    }

    [Fact]
    public async Task An_unknown_employee_cannot_be_saved()
    {
        var result = await Service().SaveAsync(12345, Request("A"));

        AssertField(result, EmployeeSalesQuotaService.EmployeeIdField, "Please enter a valid Employee ID.");
    }

    [Fact]
    public async Task A_key_saved_by_another_user_at_save_time_is_a_concurrency_conflict()
    {
        _db.AddEmployee(EmployeeId);
        _db.FailNextWrite = new DuplicateKeyException("Duplicate.");

        var result = await Service().SaveAsync(EmployeeId, Request("A", quotas: [New(December, 10m)]));

        Assert.Equal("record.concurrency_conflict", result.Error.Code);
    }

    // ---- Helpers ----

    private static SaveEmployeeSalesQuotaRequest Request(
        string indicator,
        byte[]? employeeRowVersion = null,
        SaveSalesQuotaRowRequest[]? quotas = null,
        SaveQuotaPercentageRowRequest[]? percentages = null) =>
        new() { CommissionPayableIndicator = indicator, EmployeeRowVersion = employeeRowVersion, Quotas = quotas ?? [], Percentages = percentages ?? [] };

    private static SaveSalesQuotaRowRequest New(DateTime? effectiveDate, decimal? amount) => new() { EffectiveDate = effectiveDate, QuotaAmount = amount };

    private static SaveSalesQuotaRowRequest Saved(SalesQuotaRowDto row, DateTime? effectiveDate = null, decimal? amount = null) =>
        new()
        {
            OriginalEffectiveDate = row.EffectiveDate,
            RowVersion = row.RowVersion,
            EffectiveDate = effectiveDate ?? row.EffectiveDate,
            QuotaAmount = amount ?? row.QuotaAmount,
        };

    private static SaveQuotaPercentageRowRequest NewPercentage(decimal? minimum, decimal? maximum, decimal? dollars, DateTime? effectiveDate) =>
        new() { MinimumPercentage = minimum, MaximumPercentage = maximum, DollarsPerPercentagePoint = dollars, EffectiveDate = effectiveDate };

    private static SaveQuotaPercentageRowRequest Saved(QuotaPercentageRowDto row, decimal? dollars = null) =>
        new()
        {
            Original = new QuotaPercentageKey(row.MinimumPercentage, row.MaximumPercentage, row.DollarsPerPercentagePoint),
            RowVersion = row.RowVersion,
            MinimumPercentage = row.MinimumPercentage,
            MaximumPercentage = row.MaximumPercentage,
            DollarsPerPercentagePoint = dollars ?? row.DollarsPerPercentagePoint,
            EffectiveDate = row.EffectiveDate,
        };

    private static void AssertField<T>(Result<T> result, string field, string message)
    {
        Assert.False(result.IsSuccess);
        Assert.Equal("validation.failed", result.Error.Code);
        Assert.True(result.Error.ValidationErrors!.TryGetValue(field, out var messages), $"No error for '{field}': {string.Join("; ", result.Error.ValidationErrors.Keys)}");
        Assert.Contains(message, messages);
    }
}
