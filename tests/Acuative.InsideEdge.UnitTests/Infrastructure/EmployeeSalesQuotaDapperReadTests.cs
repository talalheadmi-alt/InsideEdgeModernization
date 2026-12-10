using Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;

namespace Acuative.InsideEdge.UnitTests.Infrastructure;

/// <summary>The select aliases of the Employee Sales Quota queries must match the contract records (mapped by constructor).</summary>
public sealed class EmployeeSalesQuotaDapperReadTests
{
    private static readonly DateTime January = new(2026, 1, 1);

    [Fact]
    public async Task The_employee_maps_its_columns()
    {
        var updated = new DateTime(2026, 3, 4, 14, 5, 0);
        var dapper = new TableDapperContext().Add(
            "employee",
            ("emp_id", 7),
            ("emp_last_name", "DOE"),
            ("emp_first_name", "JOHN"),
            ("emp_type_desc", "SALES"),
            ("active_ind", "Y"),
            ("comm_payable_ind", "A"),
            ("last_update_userid", 11005),
            ("last_update_dt", updated),
            ("curr_timestamp", new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }));

        var employee = await new EmployeeSalesQuotaQueries(dapper).FindEmployeeAsync(7);

        Assert.NotNull(employee);
        Assert.Equal((7, "DOE", "JOHN", "SALES"), (employee.EmployeeId, employee.LastName, employee.FirstName, employee.EmployeeTypeDescription));
        Assert.Equal(("Y", "A", 11005, updated), (employee.ActiveIndicator, employee.CommissionPayableIndicator, employee.LastUpdateUserId, employee.LastUpdateDate));
        Assert.Equal(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }, employee.RowVersion);
    }

    [Fact]
    public async Task The_quota_and_percentage_rows_map_their_columns()
    {
        var dapper = new TableDapperContext()
            .Add(
                "emp_quota_setup",
                ("effective_dt", January),
                ("quota_amt", 1_000_000.00m),
                ("last_update_userid", 11005),
                ("last_update_dt", January),
                ("curr_timestamp", new byte[] { 1 }))
            .Add(
                "emp_quota_percentages",
                ("min_pct_value", 50.01m),
                ("max_pct_value", 100m),
                ("dollar_per_percentage_point", 1000m),
                ("effective_dt", January),
                ("last_update_userid", 11005),
                ("last_update_dt", January),
                ("curr_timestamp", new byte[] { 2 }));
        var queries = new EmployeeSalesQuotaQueries(dapper);

        var quota = Assert.Single(await queries.GetQuotasAsync(7));
        var percentage = Assert.Single(await queries.GetPercentagesAsync(7));

        Assert.Equal((January, 1_000_000m, 11005), (quota.EffectiveDate, quota.QuotaAmount, quota.LastUpdateUserId));
        Assert.Equal(new byte[] { 1 }, quota.RowVersion);
        Assert.Equal((50.01m, 100m, 1000m, (DateTime?)January), (percentage.MinimumPercentage, percentage.MaximumPercentage, percentage.DollarsPerPercentagePoint, percentage.EffectiveDate));
        Assert.Equal(new byte[] { 2 }, percentage.RowVersion);
    }

    [Fact]
    public async Task A_percentage_row_without_an_effective_date_maps_to_null()
    {
        var dapper = new TableDapperContext().Add(
            "emp_quota_percentages",
            ("min_pct_value", 0m),
            ("max_pct_value", 50m),
            ("dollar_per_percentage_point", 400m),
            ("effective_dt", new TypedNull(typeof(DateTime))),
            ("last_update_userid", 11005),
            ("last_update_dt", January),
            ("curr_timestamp", new byte[] { 3 }));

        var percentage = Assert.Single(await new EmployeeSalesQuotaQueries(dapper).GetPercentagesAsync(0));

        Assert.Null(percentage.EffectiveDate);
    }
}
