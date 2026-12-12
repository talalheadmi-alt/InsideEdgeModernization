using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// The reads of the Employee Login Activity screen for the cases the first database test does not reach: paging edges,
/// date boundaries, activity type spellings, and employees with unusual names, e-mail addresses or last-update users.
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class LoginActivityQueriesExtraDatabaseTests
{
    [LocalDatabaseFact]
    public async Task Login_activity_edge_reads_return_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new LoginActivityQueries(db.Dapper, db.Context);
        var snapshot = new ResultSnapshot("LoginActivityQueriesExtra");

        // A fixed window that ends before today, so rows written while the test runs do not change it.
        var last = (await db.QueryAsync<DateTime>(
            "SELECT MAX([last_login_dt]) FROM [dbo].[emp_login_activity] WHERE [last_login_dt] < CAST(GETDATE() - 1 AS date);")).Single().Date;
        var monthStart = last.AddDays(-30);
        LoginActivityFilter Window(string type, int? employeeId = null) => new(employeeId, type, monthStart, last);

        var total = (await queries.SearchAsync(Window("ALL"), 1, 10)).TotalCount;
        snapshot.Add("window total", total);
        var lastPage = Math.Max(1, (total + 9) / 10);
        snapshot.Add("window: page size 1", await queries.SearchAsync(Window("ALL"), 1, 1));
        snapshot.Add("window: page size 1, page 2", await queries.SearchAsync(Window("ALL"), 2, 1));
        snapshot.Add("window: last page of 10", await queries.SearchAsync(Window("ALL"), lastPage, 10));
        snapshot.Add("window: page past the end", await queries.SearchAsync(Window("ALL"), lastPage + 1, 10));
        await snapshot.AddAsync("window: page size 0", () => queries.SearchAsync(Window("ALL"), 1, 0));
        await snapshot.AddAsync("window: page 0", () => queries.SearchAsync(Window("ALL"), 0, 10));
        foreach (var type in new[] { "all", "cp", "Fl", "XX", "", "ALLX", "SLX" })
        {
            await snapshot.AddAsync($"window: activity type '{type}'", () => queries.SearchAsync(Window(type), 1, 20));
        }

        await snapshot.AddAsync("window: activity type null", () => queries.SearchAsync(Window(null!), 1, 20));

        // Date boundaries: a single day, the day with a time of day, an empty range, only an end.
        snapshot.Add("single day", await queries.SearchAsync(new LoginActivityFilter(null, "ALL", last, last), 1, 30));
        snapshot.Add("single day with times", await queries.SearchAsync(new LoginActivityFilter(null, "ALL", last.AddHours(23).AddMinutes(59), last.AddHours(1)), 1, 30));
        snapshot.Add("start after end", await queries.SearchAsync(new LoginActivityFilter(null, "ALL", last, last.AddDays(-1)), 1, 30));
        var first = (await db.QueryAsync<DateTime>("SELECT MIN([last_login_dt]) FROM [dbo].[emp_login_activity];")).Single().Date;
        snapshot.Add("first day", await queries.SearchAsync(new LoginActivityFilter(null, "ALL", null, first), 1, 30));
        snapshot.Add("before the first day", await queries.SearchAsync(new LoginActivityFilter(null, "ALL", null, first.AddDays(-1)), 1, 30));

        // Employees with each activity type in the window, and one whose last-update user is not an employee.
        var withFailures = await db.QueryAsync<int>(
            "SELECT TOP (3) [emp_id] FROM [dbo].[emp_login_activity] WHERE [activity_error] = 'Y' AND [last_login_dt] >= @monthStart AND [last_login_dt] < @end " +
            "GROUP BY [emp_id] ORDER BY COUNT(*) DESC, [emp_id];", new { monthStart, end = last.AddDays(1) });
        var withResets = await db.QueryAsync<int>(
            "SELECT TOP (3) [emp_id] FROM [dbo].[emp_login_activity] WHERE [reset_pw_by_admin] = 'Y' GROUP BY [emp_id] ORDER BY MAX([last_login_dt]) DESC, [emp_id];");
        var withUnknownUser = await db.QueryAsync<int>(
            "SELECT TOP (3) a.[emp_id] FROM [dbo].[emp_login_activity] a WHERE a.[last_login_dt] < @end AND NOT EXISTS (SELECT 1 FROM [dbo].[employee] u WHERE u.[emp_id] = a.[last_update_userid]) " +
            "GROUP BY a.[emp_id] ORDER BY a.[emp_id];", new { end = last.AddDays(1) });
        foreach (var employeeId in withFailures.Concat(withResets).Concat(withUnknownUser).Distinct())
        {
            snapshot.Add($"all time of {employeeId}", await queries.SearchAsync(new LoginActivityFilter(employeeId, "ALL", null, last), 1, 40));
            snapshot.Add($"failed logins of {employeeId}", await queries.SearchAsync(new LoginActivityFilter(employeeId, "FL", null, last), 1, 40));
            snapshot.Add($"resets of {employeeId}", await queries.SearchAsync(new LoginActivityFilter(employeeId, "RP", null, last), 1, 40));
        }

        snapshot.Add("unknown employee", await queries.SearchAsync(new LoginActivityFilter(-1, "ALL", null, null), 1, 10));
        snapshot.Add("activity of employee 0", await queries.SearchAsync(new LoginActivityFilter(0, "ALL", null, last), 1, 10));

        // FindEmployeeAsync: null, blank and padded e-mail addresses, unknown last-update user, inactive, edge ids.
        var employees = new (string Name, string Sql)[]
        {
            ("null e-mail", "SELECT TOP (3) [emp_id] FROM [dbo].[employee] WHERE [emp_email_addr] IS NULL ORDER BY [emp_id];"),
            ("blank e-mail", "SELECT TOP (3) [emp_id] FROM [dbo].[employee] WHERE [emp_email_addr] IS NOT NULL AND RTRIM([emp_email_addr]) = '' ORDER BY [emp_id];"),
            ("padded e-mail", "SELECT TOP (3) [emp_id] FROM [dbo].[employee] WHERE [emp_email_addr] LIKE '% ' OR [emp_email_addr] LIKE ' %' ORDER BY [emp_id];"),
            ("unknown last-update user", "SELECT TOP (3) e.[emp_id] FROM [dbo].[employee] e WHERE NOT EXISTS (SELECT 1 FROM [dbo].[employee] u WHERE u.[emp_id] = e.[last_update_userid]) ORDER BY e.[emp_id];"),
            ("null names", "SELECT TOP (3) [emp_id] FROM [dbo].[employee] WHERE [emp_first_name] IS NULL OR [emp_last_name] IS NULL ORDER BY [emp_id];"),
            ("inactive", "SELECT TOP (3) [emp_id] FROM [dbo].[employee] WHERE [active_ind] <> 'Y' ORDER BY [emp_id] DESC;"),
            ("newest", "SELECT TOP (3) [emp_id] FROM [dbo].[employee] ORDER BY [emp_id] DESC;"),
        };
        foreach (var (name, sql) in employees)
        {
            var ids = await db.QueryAsync<int>(sql);
            snapshot.Add($"{name}: count", ids.Count);
            foreach (var employeeId in ids)
            {
                snapshot.Add($"{name}: employee {employeeId}", await queries.FindEmployeeAsync(employeeId));
            }
        }

        snapshot.Add("employee 0", await queries.FindEmployeeAsync(0));
        snapshot.Add("employee int.MaxValue", await queries.FindEmployeeAsync(int.MaxValue));

        snapshot.Verify();
    }
}
