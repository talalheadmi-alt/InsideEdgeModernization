using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Utilities;
using Acuative.InsideEdge.Application.Utilities.Contracts;
using Acuative.InsideEdge.Application.Utilities.Services;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Results;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.UnitTests.Application.Utilities;

/// <summary>
/// Legacy Sales Commission\UtilSalesCommission.cs and SalesCommissionComponent: the period range (to the first open
/// period, December for a past year), messages 4501-4522, the View-only limit to the user's own commission, the
/// per-month ProcessEmpCommission quota value and the band walk of CalSalesComm.
/// </summary>
public sealed class SalesCommissionServiceTests
{
    private const int UserId = 12419;
    private static readonly QuotaPercentageBand[] Bands = [new(0, 50, 10), new(50, 100, 20), new(100, 999, 40)];
    private readonly FakeCommissionDb _db = new();
    private readonly FakeEmployeeSearch _search = new();

    private SalesCommissionService Service(PermissionLevel level = PermissionLevel.Update, int? userId = UserId, int minimumYear = 2013) =>
        new(_db, _db, _search, new FakeFormPermissions(level), new FakeCurrentUser(userId),
            Options.Create(new UtilityOptions { SalesCommissionMinimumYear = minimumYear }), NullLogger<SalesCommissionService>.Instance);

    private static IReadOnlyDictionary<string, string[]> Errors<T>(Result<T> result)
    {
        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        return result.Error.ValidationErrors!;
    }

    private void Payable(int id, string indicator = "Y") => _db.Employees[id] = new CommissionEmployeeDto(id, "DOE, JOHN", "SALES", indicator);

    // ---- CalSalesComm ----

    [Theory]
    [InlineData(30000, 100000, 0, 0, 300)]           // 30 %: 30 points at 10
    [InlineData(40000, 100000, 35000, 0, 1000)]      // 75 %: 50 at 10 + 25 at 20
    [InlineData(10000, 100000, 100000, 1500, 400)]   // 110 %: 500 + 1000 + 400 = 1900, less 1500 earned before
    [InlineData(50000, 100000, 0, 0, 500)]           // exactly 50 % stays in the first band (maximum inclusive)
    [InlineData(0, 100000, 0, 0, 0)]                 // 0 % is in no band (minimum exclusive)
    [InlineData(10000, 100000, 0, 250, -150)]        // earned more before than now: negative adjustment
    public void Commission_walks_the_bands_down_from_the_attainment(decimal value, decimal quota, decimal quotaBefore, decimal earnedBefore, decimal expected) =>
        Assert.Equal(expected, SalesCommissionService.CalculateCommission(value, quota, quotaBefore, earnedBefore, Bands));

    [Fact]
    public void Attainment_is_rounded_to_two_decimals_before_the_bands() =>
        // 33333 / 100000 = 33.333 % -> 33.33 points * 10
        Assert.Equal(333.30m, SalesCommissionService.CalculateCommission(33333, 100000, 0, 0, Bands));

    [Fact]
    public void Without_a_quota_amount_the_value_itself_is_the_attainment() =>
        Assert.Equal(400m, SalesCommissionService.CalculateCommission(40, 0, 0, 0, Bands));

    [Fact]
    public void Attainment_above_every_band_earns_nothing() =>
        Assert.Equal(0m, SalesCommissionService.CalculateCommission(2000000, 100000, 0, 0, Bands));

    [Fact]
    public void Without_bands_nothing_is_earned() =>
        Assert.Equal(-20m, SalesCommissionService.CalculateCommission(30000, 100000, 0, 20, []));

    // ---- GetProdQuotaRetirementMultiplier ----

    [Theory]
    [InlineData(5.9, 80)]     // below the lowest margin row: its retirement
    [InlineData(10, 100)]     // the lowest margin itself is inside
    [InlineData(20.4, 100)]   // inside: the row of the whole margin
    [InlineData(60.99, 100)]  // the whole margin 60 is the highest row: inside
    [InlineData(61, 120)]     // above the highest margin row: its retirement
    public void The_retirement_multiplier_uses_the_low_or_high_row_outside_the_margins(decimal margin, decimal percent) =>
        Assert.Equal(percent / 100, SalesCommissionService.RetirementMultiplier(margin, new ProductMarginRetirement(100, 10, 80, 60, 120)));

    [Fact]
    public void Without_margin_rows_no_product_quota_is_retired() =>
        Assert.Equal(0m, SalesCommissionService.RetirementMultiplier(25, null));

    // ---- Employee (messages 4503, 4515) ----

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(8)]
    public async Task An_unknown_employee_is_not_valid(int employeeId)
    {
        Assert.Equal(["Please enter a Valid Employee."], Errors(await Service().GetEmployeeAsync(employeeId))[SalesCommissionService.EmployeeField]);
    }

    [Fact]
    public async Task The_last_name_search_lists_active_and_inactive_employees_by_prefix()
    {
        var found = await Service().SearchEmployeesAsync("  do ");

        Assert.Equal("do", _search.LastPrefix);
        Assert.Equal([7, 8], found.Select(e => e.EmployeeId));
        Assert.Contains(found, e => e.ActiveIndicator == "N");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task A_blank_last_name_searches_nothing(string? lastName)
    {
        Assert.Empty(await Service().SearchEmployeesAsync(lastName));
        Assert.Null(_search.LastPrefix);
    }

    [Theory]
    [InlineData("N")]
    [InlineData(null)]
    public async Task An_employee_not_commission_payable_is_not_eligible(string? indicator)
    {
        _db.Employees[7] = new CommissionEmployeeDto(7, "DOE, JOHN", "SALES", indicator);

        Assert.Equal(["This employee is not eligible for sales commission."], Errors(await Service().GetEmployeeAsync(7))[SalesCommissionService.EmployeeField]);
    }

    [Fact]
    public async Task A_payable_employee_is_returned()
    {
        Payable(7);

        Assert.Equal(7, (await Service().GetEmployeeAsync(7)).Value.EmployeeId);
    }

    // ---- Period (messages 4502, 4522) and range ----

    [Theory]
    [InlineData(2026, 0)]
    [InlineData(2026, 13)]
    [InlineData(0, 5)]
    public async Task A_period_needs_a_year_and_a_month(int year, int month)
    {
        _db.OpenPeriod = new(2026, 4);

        Assert.Equal(["Please select the Period Year/Month."], Errors(await Service().GetRangeAsync(year, month))[SalesCommissionService.PeriodField]);
    }

    [Fact]
    public async Task Years_before_the_configured_minimum_cannot_be_recalculated()
    {
        _db.OpenPeriod = new(2026, 4);

        Assert.Equal(
            ["Sales Commission cannot be recalculated for Period Years less than 2013"],
            Errors(await Service().GetRangeAsync(2012, 1))[SalesCommissionService.PeriodField]);
        Assert.True((await Service(minimumYear: 0).GetRangeAsync(2012, 1)).IsSuccess);
    }

    [Fact]
    public async Task The_range_runs_to_the_open_month_of_the_same_year()
    {
        _db.OpenPeriod = new(2026, 4);

        Assert.Equal(new CommissionRangeDto(2026, 2, 4), (await Service().GetRangeAsync(2026, 2)).Value);
    }

    [Fact]
    public async Task The_range_of_a_past_year_runs_to_December()
    {
        _db.OpenPeriod = new(2026, 4);

        Assert.Equal(new CommissionRangeDto(2025, 6, 12), (await Service().GetRangeAsync(2025, 6)).Value);
    }

    [Fact]
    public async Task The_range_of_a_year_after_the_open_period_is_empty()
    {
        _db.OpenPeriod = new(2025, 11);

        Assert.Equal(new CommissionRangeDto(2026, 1, 0), (await Service().GetRangeAsync(2026, 1)).Value);
    }

    [Fact]
    public async Task Without_an_open_period_there_is_no_range()
    {
        Assert.Equal(["There is no open period."], Errors(await Service().GetRangeAsync(2026, 2))[SalesCommissionService.PeriodField]);
    }

    // ---- Run ----

    [Fact]
    public async Task Run_needs_a_signed_in_user()
    {
        Assert.Equal(AuthErrors.NotAuthenticated, (await Service(userId: null).RunAsync(new RunCommissionRequest(7, 2026, 1))).Error);
    }

    [Fact]
    public async Task Run_checks_the_employee_and_the_period_together()
    {
        _db.OpenPeriod = new(2026, 4);

        var errors = Errors(await Service().RunAsync(new RunCommissionRequest(8, 2026, 13)));

        Assert.True(errors.ContainsKey(SalesCommissionService.EmployeeField));
        Assert.True(errors.ContainsKey(SalesCommissionService.PeriodField));
        Assert.Empty(_db.SummaryCalls);
    }

    [Fact]
    public async Task Run_without_an_open_period_does_nothing()
    {
        Payable(7);

        Assert.True((await Service().RunAsync(new RunCommissionRequest(7, 2026, 1))).IsFailure);
        Assert.Empty(_db.SummaryCalls);
    }

    [Theory]
    [InlineData(7)]
    [InlineData(0)]
    [InlineData(null)]
    public async Task A_view_only_user_runs_only_his_own_commission(int? requested)
    {
        _db.OpenPeriod = new(2026, 1);
        Payable(UserId);

        var result = await Service(PermissionLevel.View).RunAsync(new RunCommissionRequest(requested, 2026, 1));

        Assert.True(result.IsSuccess);
        Assert.Equal([(UserId, 2026, 1)], _db.SummaryCalls);
        Assert.Equal(UserId, _db.ReportCall!.Value.Employee);
    }

    [Fact]
    public async Task A_view_only_user_who_is_not_payable_gets_message_4503()
    {
        _db.OpenPeriod = new(2026, 1);
        Payable(UserId, "N");

        Assert.Equal(
            ["This employee is not eligible for sales commission."],
            Errors(await Service(PermissionLevel.View).RunAsync(new RunCommissionRequest(0, 2026, 1)))[SalesCommissionService.EmployeeField]);
    }

    [Fact]
    public async Task Run_calculates_every_month_from_the_chosen_one_to_the_open_month_then_reports_them()
    {
        _db.OpenPeriod = new(2026, 4);
        Payable(7);
        _db.QuotaAmounts[7] = 100000;
        _db.Summaries[7] = new CommissionSummary(7, 0, 0, 0, 0, 1000, 0, 0);

        var result = await Service().RunAsync(new RunCommissionRequest(7, 2026, 2));

        Assert.True(result.IsSuccess);
        Assert.Equal([(7, 2026, 2), (7, 2026, 3), (7, 2026, 4)], _db.SummaryCalls);
        Assert.Equal([new DateTime(2026, 2, 1), new DateTime(2026, 3, 1), new DateTime(2026, 4, 1)], _db.QuotaDates.Select(q => q.Date));
        Assert.Equal((7, 2026, 2, 4), _db.ReportCall);
        Assert.Equal(3, _db.Saved.Count);
        Assert.Single(result.Value.Rows);
    }

    [Fact]
    public async Task Run_for_all_employees_processes_every_employee_of_the_summary()
    {
        _db.OpenPeriod = new(2026, 1);
        _db.Summaries[7] = new CommissionSummary(7, 0, 0, 0, 0, 1000, 0, 0);
        _db.Summaries[9] = new CommissionSummary(9, 0, 0, 0, 0, 2000, 0, 0);
        _db.QuotaAmounts[7] = 100000;
        _db.QuotaAmounts[9] = 100000;

        var result = await Service().RunAsync(new RunCommissionRequest(0, 2026, 1));

        Assert.True(result.IsSuccess);
        Assert.Equal([(0, 2026, 1)], _db.SummaryCalls);
        Assert.Equal([7, 9], _db.Saved.Select(s => s.Values.EmployeeId).Order());
        Assert.Equal(0, _db.ReportCall!.Value.Employee);
    }

    [Fact]
    public async Task An_employee_without_a_quota_is_skipped_and_reported()
    {
        _db.OpenPeriod = new(2026, 2);
        _db.Summaries[7] = new CommissionSummary(7, 0, 0, 0, 0, 1000, 0, 0);
        _db.Summaries[9] = new CommissionSummary(9, 0, 0, 0, 0, 1000, 0, 0);
        _db.QuotaAmounts[9] = 50000;

        var result = await Service().RunAsync(new RunCommissionRequest(null, 2026, 1));

        Assert.Equal([7], result.Value.SkippedEmployees);
        Assert.All(_db.Saved, s => Assert.Equal(9, s.Values.EmployeeId));
        Assert.Equal(2, _db.Saved.Count);
    }

    [Fact]
    public async Task A_year_after_the_open_period_calculates_and_reports_nothing()
    {
        _db.OpenPeriod = new(2025, 11);
        Payable(7);

        var result = await Service().RunAsync(new RunCommissionRequest(7, 2026, 1));

        Assert.True(result.IsSuccess);
        Assert.Empty(_db.SummaryCalls);
        Assert.Null(_db.ReportCall);
        Assert.Empty(result.Value.Rows);
    }

    [Fact]
    public async Task The_quota_value_nets_the_credits_and_retires_product_sales_by_their_margin()
    {
        _db.OpenPeriod = new(2026, 1);
        Payable(7);
        _db.QuotaAmounts[7] = 100000;
        _db.EarnedBefore[7] = (100, 2500);
        _db.Bands[7] = Bands;
        _db.Margin = new ProductMarginRetirement(50, 10, 25, 60, 120);
        _db.Summaries[7] = new CommissionSummary(7, 10000, 8000, 2000, 1000, 20000, 5000, 1000);
        _db.Credits[7] = new CommissionCredits(1000, 500, 0, 0, 2000, 1000, 500, 500);

        await Service().RunAsync(new RunCommissionRequest(7, 2026, 1));

        // Product 9000 + SmartNet 2000 sold for 7500 + 1000: margin 22.72 % -> row 22 retires 50 %: 5500.
        // Labor 20000 - 2000 - 1000 = 17000; maintenance 5000 + 1000 - 500 - 500 = 5000; value 27500.
        // (27500 + 2500 before) / 100000 = 30 % -> 300, less 100 earned before = 200.
        Assert.Equal([22m], _db.MarginsAsked);
        var (values, user) = Assert.Single(_db.Saved);
        Assert.Equal(new CommissionValues(7, 2026, 1, 9000, 5500, 17000, 5000, 200, 2000, 1000, 7500), values);
        Assert.Equal(UserId, user);
    }

    [Fact]
    public async Task Without_product_sales_no_margin_is_looked_up()
    {
        _db.OpenPeriod = new(2026, 1);
        Payable(7);
        _db.QuotaAmounts[7] = 100000;
        _db.Summaries[7] = new CommissionSummary(7, 0, 0, 0, 0, 30000, 0, 0);
        _db.Bands[7] = Bands;

        await Service().RunAsync(new RunCommissionRequest(7, 2026, 1));

        Assert.Empty(_db.MarginsAsked);
        var values = Assert.Single(_db.Saved).Values;
        Assert.Equal(0m, values.ProductQuota);
        Assert.Equal(300m, values.Commission);
    }
}
