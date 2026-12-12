using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// The reads of the Employee Sales Quota screen for the cases the first database test does not reach: employees with
/// several employee types, without one, with an unknown or blank last-update user or commission indicator, and edge keys.
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class EmployeeSalesQuotaQueriesExtraDatabaseTests
{
    [LocalDatabaseFact]
    public async Task Employee_sales_quota_edge_reads_return_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new EmployeeSalesQuotaQueries(db.Dapper, db.Context);
        var snapshot = new ResultSnapshot("EmployeeSalesQuotaQueriesExtra");

        var groups = new (string Name, string Sql)[]
        {
            ("several employee types", "SELECT TOP (5) [emp_id] FROM [dbo].[emp_emp_type] GROUP BY [emp_id] HAVING COUNT(*) > 1 ORDER BY [emp_id];"),
            ("several employee types, newest", "SELECT TOP (3) [emp_id] FROM [dbo].[emp_emp_type] GROUP BY [emp_id] HAVING COUNT(*) > 1 ORDER BY [emp_id] DESC;"),
            ("no employee type", "SELECT TOP (3) e.[emp_id] FROM [dbo].[employee] e WHERE NOT EXISTS (SELECT 1 FROM [dbo].[emp_emp_type] x WHERE x.[emp_id] = e.[emp_id]) ORDER BY e.[emp_id];"),
            ("unknown last-update user", "SELECT TOP (3) e.[emp_id] FROM [dbo].[employee] e JOIN [dbo].[emp_emp_type] x ON x.[emp_id] = e.[emp_id] WHERE NOT EXISTS (SELECT 1 FROM [dbo].[employee] u WHERE u.[emp_id] = e.[last_update_userid]) GROUP BY e.[emp_id] ORDER BY e.[emp_id];"),
            ("null commission indicator", "SELECT TOP (3) e.[emp_id] FROM [dbo].[employee] e JOIN [dbo].[emp_emp_type] x ON x.[emp_id] = e.[emp_id] WHERE e.[comm_payable_ind] IS NULL GROUP BY e.[emp_id] ORDER BY e.[emp_id];"),
            ("blank commission indicator", "SELECT TOP (3) e.[emp_id] FROM [dbo].[employee] e JOIN [dbo].[emp_emp_type] x ON x.[emp_id] = e.[emp_id] WHERE RTRIM(e.[comm_payable_ind]) = '' GROUP BY e.[emp_id] ORDER BY e.[emp_id];"),
            ("commission indicator Y", "SELECT TOP (3) e.[emp_id] FROM [dbo].[employee] e JOIN [dbo].[emp_emp_type] x ON x.[emp_id] = e.[emp_id] WHERE e.[comm_payable_ind] = 'Y' GROUP BY e.[emp_id] ORDER BY e.[emp_id] DESC;"),
            ("inactive", "SELECT TOP (3) e.[emp_id] FROM [dbo].[employee] e JOIN [dbo].[emp_emp_type] x ON x.[emp_id] = e.[emp_id] WHERE e.[active_ind] <> 'Y' GROUP BY e.[emp_id] ORDER BY e.[emp_id] DESC;"),
            ("most quotas", "SELECT TOP (3) [emp_id] FROM [dbo].[emp_quota_setup] GROUP BY [emp_id] ORDER BY COUNT(*) DESC, [emp_id];"),
            ("most percentages", "SELECT TOP (3) [emp_id] FROM [dbo].[emp_quota_percentages] GROUP BY [emp_id] ORDER BY COUNT(*) DESC, [emp_id];"),
            ("percentages without an employee row", "SELECT TOP (3) p.[emp_id] FROM [dbo].[emp_quota_percentages] p WHERE NOT EXISTS (SELECT 1 FROM [dbo].[employee] e WHERE e.[emp_id] = p.[emp_id]) GROUP BY p.[emp_id] ORDER BY p.[emp_id];"),
        };

        foreach (var (name, sql) in groups)
        {
            var employees = await db.QueryAsync<int>(sql);
            snapshot.Add($"{name}: count", employees.Count);
            foreach (var employeeId in employees)
            {
                snapshot.Add($"{name}: employee {employeeId}", await queries.FindEmployeeAsync(employeeId));
                snapshot.Add($"{name}: quotas of {employeeId}", await queries.GetQuotasAsync(employeeId));
                snapshot.Add($"{name}: percentages of {employeeId}", await queries.GetPercentagesAsync(employeeId));
            }
        }

        foreach (var employeeId in new[] { 0, int.MaxValue, int.MinValue })
        {
            snapshot.Add($"employee {employeeId}", await queries.FindEmployeeAsync(employeeId));
            snapshot.Add($"quotas of {employeeId}", await queries.GetQuotasAsync(employeeId));
            snapshot.Add($"percentages of {employeeId}", await queries.GetPercentagesAsync(employeeId));
        }

        snapshot.Verify();
    }
}
