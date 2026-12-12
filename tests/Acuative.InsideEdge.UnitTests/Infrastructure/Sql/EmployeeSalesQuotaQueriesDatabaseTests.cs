using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>Every read of the Employee Sales Quota screen against a local copy of the legacy database (see <see cref="ResultSnapshot"/>).</summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class EmployeeSalesQuotaQueriesDatabaseTests
{
    [LocalDatabaseFact]
    public async Task Employee_sales_quota_reads_return_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new EmployeeSalesQuotaQueries(db.Dapper, db.Context);
        var snapshot = new ResultSnapshot("EmployeeSalesQuotaQueries");

        var employees = await db.QueryAsync<int>(
            "SELECT [emp_id] FROM [dbo].[emp_quota_setup] UNION SELECT [emp_id] FROM [dbo].[emp_quota_percentages] " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (5) [emp_id] FROM [dbo].[employee] ORDER BY [emp_id]) f ORDER BY 1;");
        Assert.NotEmpty(employees);

        foreach (var employeeId in employees.Append(-1))
        {
            snapshot.Add($"employee {employeeId}", await queries.FindEmployeeAsync(employeeId));
            snapshot.Add($"quotas of {employeeId}", await queries.GetQuotasAsync(employeeId));
            snapshot.Add($"percentages of {employeeId}", await queries.GetPercentagesAsync(employeeId));
        }

        snapshot.Verify();
    }
}
