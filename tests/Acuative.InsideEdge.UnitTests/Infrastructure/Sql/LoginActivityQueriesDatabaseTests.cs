using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>Every read of the Employee Login Activity screen against a local copy of the legacy database (see <see cref="ResultSnapshot"/>).</summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class LoginActivityQueriesDatabaseTests
{
    private static readonly string[] ActivityTypes = ["ALL", "CP", "FP", "SL", "RP", "FL"];

    [LocalDatabaseFact]
    public async Task Login_activity_reads_return_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new LoginActivityQueries(db.Dapper, db.Context);
        var snapshot = new ResultSnapshot("LoginActivityQueries");

        var employees = await db.QueryAsync<int>(
            "SELECT TOP (5) [emp_id] FROM [dbo].[emp_login_activity] GROUP BY [emp_id] ORDER BY COUNT(*) DESC, [emp_id];");
        var last = (await db.QueryAsync<DateTime>("SELECT MAX([last_login_dt]) FROM [dbo].[emp_login_activity];")).Single().Date;
        Assert.NotEmpty(employees);

        snapshot.Add("everything", await queries.SearchAsync(new LoginActivityFilter(null, "ALL", null, null), 1, 50));
        snapshot.Add("everything, page 3 of 20", await queries.SearchAsync(new LoginActivityFilter(null, "ALL", null, null), 3, 20));
        foreach (var type in ActivityTypes)
        {
            snapshot.Add($"{type} in the last week", await queries.SearchAsync(new LoginActivityFilter(null, type, last.AddDays(-7), last), 1, 100));
            snapshot.Add($"{type} of {employees[0]}", await queries.SearchAsync(new LoginActivityFilter(employees[0], type, null, null), 1, 50));
        }

        snapshot.Add("from the last day", await queries.SearchAsync(new LoginActivityFilter(null, "ALL", last, null), 1, 50));
        snapshot.Add("until a month before", await queries.SearchAsync(new LoginActivityFilter(null, "ALL", null, last.AddMonths(-1)), 2, 50));
        foreach (var employeeId in employees.Append(-1))
        {
            snapshot.Add($"activity of {employeeId}", await queries.SearchAsync(new LoginActivityFilter(employeeId, "ALL", last.AddYears(-1), last), 1, 50));
            snapshot.Add($"employee {employeeId}", await queries.FindEmployeeAsync(employeeId));
        }

        snapshot.Verify();
    }
}
