using System.Globalization;
using Acuative.InsideEdge.Application.Utilities.Contracts;
using Acuative.InsideEdge.Application.Utilities.Services;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.UnitTests.Application.Utilities;

/// <summary>
/// Legacy Payroll\PayrollExport.cs: the W2 year and period combos, the Locked / Not Locked grids of the period that ends
/// on the chosen date, and "Export Payroll File" (ADP file EPIQG6{week}.csv of the locked payroll).
/// </summary>
public sealed class PayrollExportServiceTests
{
    private static readonly DateTime WeekEnd = new(2026, 3, 7);
    private readonly FakePayrollDb _db = new();

    private PayrollExportService Service() => new(_db);

    private static PayrollPeriodDto Period(DateTime end, int number, int year = 2026) => new(end.AddDays(6), end.AddDays(-6), end, number, year, "N");

    private static PayrollRowDto Row(
        string? payrollNumber = "A12",
        decimal straight = 0, decimal travel = 0, decimal overtime = 0, decimal doubleTime = 0, decimal idle = 0, decimal callout = 0,
        decimal onCall = 0, decimal holiday = 0, decimal paidTimeOff = 0, decimal bereavement = 0, decimal juryDuty = 0,
        decimal car = 0, decimal overnight = 0, decimal expenses = 0) =>
        new(1, 100, "DOE, JOHN", payrollNumber, straight, travel, overtime, doubleTime, idle, callout, onCall, holiday, paidTimeOff,
            bereavement, juryDuty, car, overnight, expenses);

    [Fact]
    public async Task Years_are_the_distinct_W2_years_newest_first()
    {
        _db.Periods.AddRange([Period(new(2025, 12, 27), 52, 2025), Period(new(2026, 1, 3), 1), Period(new(2026, 1, 10), 2)]);

        Assert.Equal([2026, 2025], await Service().GetYearsAsync());
    }

    [Theory]
    [InlineData(2026, 2026)]
    [InlineData(0, null)]
    [InlineData(null, null)]
    public async Task Periods_are_filtered_by_a_positive_year_only(int? year, int? expected)
    {
        await Service().GetPeriodsAsync(year);

        Assert.Equal(expected, _db.LastYear);
    }

    [Fact]
    public async Task Data_reads_the_locked_and_not_locked_payroll_of_the_date_without_its_time()
    {
        _db.Locked.Add(Row(straight: 40));
        _db.NotLocked.Add(Row("B1", straight: 8));

        var data = await Service().GetDataAsync(WeekEnd.AddHours(15));

        Assert.Single(data.Locked);
        Assert.Equal("B1", Assert.Single(data.NotLocked).PayrollNumber);
        Assert.All(_db.DatesRead, d => Assert.Equal(WeekEnd, d));
    }

    [Fact]
    public void The_file_starts_with_the_legacy_header_and_uses_CRLF()
    {
        var file = PayrollExportService.BuildFile("07", [Row(straight: 1)]);

        Assert.StartsWith(PayrollExportService.FileHeader + "\r\n", file, StringComparison.Ordinal);
        Assert.EndsWith("\r\n", file, StringComparison.Ordinal);
        Assert.Equal(2, file.Split("\r\n", StringSplitOptions.RemoveEmptyEntries).Length);
    }

    [Fact]
    public void Each_pay_type_has_its_legacy_code_in_the_header_column_order()
    {
        var file = PayrollExportService.BuildFile("07", [Row(
            straight: 40, overtime: 2.5m, travel: 3, idle: 4, holiday: 8, paidTimeOff: 6, callout: 1.5m, onCall: 2,
            doubleTime: 0.5m, juryDuty: 7, bereavement: 5, expenses: 12.75m, overnight: 50, car: 100)]);

        Assert.Equal(
            "QG6,Batch07,A12,40,2.5,11,3,Y,4,H,8,L,6,60,1.5,63,2,DT,0.5,J,7,D,5,J,-12.75,1,-50,C,100",
            file.Split("\r\n")[1]);
    }

    [Fact]
    public void Zero_values_and_their_codes_are_left_blank()
    {
        var line = PayrollExportService.BuildFile("07", [Row(straight: 40)]).Split("\r\n")[1];

        Assert.Equal("QG6,Batch07,A12,40" + new string(',', 25), line);
        Assert.Equal(PayrollExportService.FileHeader.Count(c => c == ','), line.Count(c => c == ',') + 1);
    }

    [Fact]
    public void Amounts_use_a_dot_whatever_the_server_culture()
    {
        var culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            Assert.Contains(",2.5,", PayrollExportService.BuildFile("01", [Row(straight: 1, overtime: 2.5m)]), StringComparison.Ordinal);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Fact]
    public void Rows_keep_their_order_and_a_missing_payroll_number_is_blank()
    {
        var lines = PayrollExportService.BuildFile("07", [Row("A1", straight: 1), Row(null, straight: 2), Row("A3", straight: 3)]).Split("\r\n");

        Assert.StartsWith("QG6,Batch07,A1,1,", lines[1], StringComparison.Ordinal);
        Assert.StartsWith("QG6,Batch07,,2,", lines[2], StringComparison.Ordinal);
        Assert.StartsWith("QG6,Batch07,A3,3,", lines[3], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(5, "EPIQG605.csv", "Batch05")]
    [InlineData(12, "EPIQG612.csv", "Batch12")]
    public async Task The_file_is_named_after_the_two_digit_payroll_number_of_the_period(int number, string fileName, string batch)
    {
        _db.Periods.Add(Period(WeekEnd, number));
        _db.Locked.Add(Row(straight: 8));

        var file = await Service().BuildFileAsync(WeekEnd.AddHours(9));

        Assert.True(file.IsSuccess);
        Assert.Equal(fileName, file.Value.FileName);
        Assert.Contains("QG6," + batch + ",", file.Value.Content, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Without_locked_payroll_there_is_no_data_to_export()
    {
        _db.Periods.Add(Period(WeekEnd, 5));
        _db.NotLocked.Add(Row(straight: 8));

        AssertNoData(await Service().BuildFileAsync(WeekEnd));
    }

    [Fact]
    public async Task Without_a_period_ending_on_the_date_there_is_no_data_to_export()
    {
        _db.Periods.Add(Period(WeekEnd.AddDays(7), 6));
        _db.Locked.Add(Row(straight: 8));

        AssertNoData(await Service().BuildFileAsync(WeekEnd));
    }

    [Fact]
    public async Task No_date_reads_no_payroll()
    {
        AssertNoData(await Service().BuildFileAsync(default));
        Assert.Empty(_db.DatesRead);
    }

    private static void AssertNoData(Result<PayrollFileDto> result)
    {
        Assert.True(result.IsFailure);
        Assert.Equal(["There is no data to export."], result.Error.ValidationErrors![PayrollExportService.PayrollDateField]);
    }
}
