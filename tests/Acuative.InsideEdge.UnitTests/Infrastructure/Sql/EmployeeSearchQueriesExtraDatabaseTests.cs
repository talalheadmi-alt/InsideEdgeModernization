using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// The employee search beyond <see cref="EmployeeSearchQueriesDatabaseTests"/>: LIKE special characters, spaces, case,
/// long and exact names, and an employee with several employee types (seeded inside the rolled-back transaction).
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class EmployeeSearchQueriesExtraDatabaseTests
{
    [LocalDatabaseFact]
    public async Task Employee_search_edges_return_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new EmployeeSearchQueries(db.Context);
        var snapshot = new ResultSnapshot("EmployeeSearchQueriesExtra");

        var longest = (await db.QueryAsync<string>(
            "SELECT TOP (1) [emp_last_name] FROM [dbo].[employee] ORDER BY LEN([emp_last_name]) DESC, [emp_id];"))[0];
        var spaced = (await db.QueryAsync<string>(
            "SELECT TOP (1) LEFT([emp_last_name], CHARINDEX(' ', [emp_last_name])) FROM [dbo].[employee] WHERE CHARINDEX(' ', RTRIM([emp_last_name])) > 1 ORDER BY [emp_id];"))[0];
        var hyphened = (await db.QueryAsync<string>(
            "SELECT TOP (1) LEFT([emp_last_name], CHARINDEX('-', [emp_last_name])) FROM [dbo].[employee] WHERE CHARINDEX('-', [emp_last_name]) > 1 ORDER BY [emp_id];"))
            .FirstOrDefault() ?? "-";

        var prefixes = new[]
        {
            "\\", "]", "^", "-", "*", "5", " ", "  ", "%%", "a_b", "[A-C]", "[a]", "S%", "S_", "s\\", "mc", "Mc", "o'", "de ", "É", "ü",
            "SMITH ", " S", "Z", "zz", "Q", longest, longest.ToLowerInvariant(), longest + "X", new string('A', 69), new string('A', 75),
            spaced, spaced.TrimEnd(), hyphened, "B", "C", "J", "M", "W",
        };

        var index = 0;
        foreach (var prefix in prefixes)
        {
            // The scenario name hides the real names (index only for looked-up values).
            var label = prefix == longest || prefix == longest.ToLowerInvariant() || prefix == longest + "X" || prefix == spaced || prefix == spaced.TrimEnd() || prefix == hyphened
                ? $"looked-up #{index}"
                : $"'{prefix}'";
            await snapshot.AddOutcomeAsync($"search {label}", () => queries.SearchByLastNameAsync(prefix));
            index++;
        }

        snapshot.Verify();
    }

    [LocalDatabaseFact]
    public async Task Search_of_an_employee_with_several_types_returns_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new EmployeeSearchQueries(db.Context);
        var snapshot = new ResultSnapshot("EmployeeSearchQueriesExtra.Seeded");

        // The employee with the most unique last name among those with one type; a second type is added.
        var employee = (await db.QueryAsync<(int EmployeeId, string LastName, string TypeCode, int UserId)>(
            "SELECT TOP (1) e.[emp_id], e.[emp_last_name], t.[emp_type_cd], t.[last_update_userid] FROM [dbo].[employee] e " +
            "JOIN [dbo].[emp_emp_type] t ON t.[emp_id] = e.[emp_id] " +
            "WHERE (SELECT COUNT(*) FROM [dbo].[employee] y WHERE y.[emp_last_name] = e.[emp_last_name]) = 1 " +
            "ORDER BY e.[emp_id];"))[0];
        var added = (await db.QueryAsync<string>(
            "SELECT TOP (1) [emp_type_cd] FROM [dbo].[emp_type] WHERE [emp_type_cd] <> @code ORDER BY [emp_type_cd];", new { code = employee.TypeCode }))[0];

        snapshot.Add("before", await queries.SearchByLastNameAsync(employee.LastName.TrimEnd()));
        await db.Dapper.ExecuteAsync(
            "INSERT INTO [dbo].[emp_emp_type] ([emp_type_cd], [emp_id], [last_update_userid], [last_update_dt]) VALUES (@code, @id, @user, '2001-01-01');",
            new { code = added, id = employee.EmployeeId, user = employee.UserId });

        // Rows of one employee tie on the sort keys, so their order is not defined: compare them sorted.
        var rows = await queries.SearchByLastNameAsync(employee.LastName.TrimEnd());
        snapshot.Add("two types (sorted)", rows.OrderBy(r => r.EmployeeId).ThenBy(r => r.EmployeeTypeDescription, StringComparer.Ordinal).ToList());

        snapshot.Verify();
    }
}
