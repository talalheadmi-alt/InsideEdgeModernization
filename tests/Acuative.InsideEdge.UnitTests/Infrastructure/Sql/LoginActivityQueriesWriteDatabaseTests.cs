using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// The writes of the Employee Login Activity screen (the legacy procedures usp_employee_u_emp_login_activity and
/// usp_employee_i_emp_login_activity, which only touch dbo.emp_login_activity), each scenario in its own transaction
/// that is rolled back. New activity rows (identity above IDENT_CURRENT before the calls) are numbered in order instead of by their identity.
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class LoginActivityQueriesWriteDatabaseTests
{
    private const string ActivityColumns =
        "ROW_NUMBER() OVER (ORDER BY [activity_id]) AS [new_row_number], [emp_id], DATEDIFF(day, GETDATE(), [last_login_dt]) AS [login_day_offset], [ip_address], [changed_pw], [forgot_pw], [successful_login], " +
        "[last_update_userid], [last_update_dt], [activity_error], [comments], [reset_pw_by_admin], " +
        "CASE WHEN [web_pw_history] IS NULL THEN 'null' ELSE 'set' END AS [web_pw_history_state]";

    [LocalDatabaseFact]
    public async Task Login_activity_writes_have_the_recorded_effects()
    {
        var snapshot = new ResultSnapshot("LoginActivityQueriesWrites");

        await AdministratorResetAsync(snapshot);
        await MarkTodaysPasswordChangeAsync(snapshot);

        snapshot.Verify();
    }

    private static async Task<(int Employee, int Administrator, int Before)> InputsAsync(LocalDatabase db)
    {
        var employee = (await db.QueryAsync<int>(
            "SELECT TOP (1) [emp_id] FROM [dbo].[employee] WHERE [active_ind] = 'Y' AND [emp_id] > 0 ORDER BY [emp_id] DESC;")).Single();
        var administrator = (await db.QueryAsync<int>("SELECT TOP (1) [emp_id] FROM [dbo].[employee] WHERE [active_ind] = 'Y' AND [emp_id] > 0 ORDER BY [emp_id];")).Single();
        var before = (await db.QueryAsync<int>("SELECT CAST(IDENT_CURRENT('dbo.emp_login_activity') AS int);")).Single();
        return (employee, administrator, before);
    }

    private static Task<IReadOnlyList<SortedDictionary<string, object?>>> NewRowsAsync(LocalDatabase db, int before) =>
        db.ReadRowsAsync($"SELECT {ActivityColumns} FROM [dbo].[emp_login_activity] WHERE [activity_id] > @before ORDER BY [activity_id];", new { before });

    private static async Task AdministratorResetAsync(ResultSnapshot snapshot)
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new LoginActivityQueries(db.Dapper, db.Context);
        var (employee, administrator, before) = await InputsAsync(db);
        var unknown = (await db.QueryAsync<int>("SELECT MAX([emp_id]) + 1000 FROM [dbo].[employee];")).Single();

        await snapshot.AddOutcomeAsync("reset: with an address", () => queries.AddAdministratorResetAsync(employee, "10.1.2.3", administrator, "Reset by the administrator."));
        await snapshot.AddOutcomeAsync("reset: null address", () => queries.AddAdministratorResetAsync(employee, null, administrator, "No address."));
        await snapshot.AddOutcomeAsync("reset: empty address and comments", () => queries.AddAdministratorResetAsync(employee, "", administrator, ""));
        await snapshot.AddOutcomeAsync("reset: padded values", () => queries.AddAdministratorResetAsync(employee, "  10.0.0.1  ", administrator, "  padded  "));
        await snapshot.AddOutcomeAsync("reset: 50-character address, 500-character comments", () =>
            queries.AddAdministratorResetAsync(employee, new string('a', 50), administrator, new string('c', 500)));
        await snapshot.AddOutcomeAsync("reset: longer address and comments", () =>
            queries.AddAdministratorResetAsync(employee, new string('b', 49) + "XYZ", administrator, new string('d', 499) + "XYZ"));
        await snapshot.AddOutcomeAsync("reset: non-ASCII comments", () => queries.AddAdministratorResetAsync(employee, "::1", administrator, "Réinitialisé – ok"));
        await snapshot.AddOutcomeAsync("reset: unknown administrator", () => queries.AddAdministratorResetAsync(employee, null, -1, "unknown administrator"));
        snapshot.Add("reset: new rows", await NewRowsAsync(db, before));
        await snapshot.AddOutcomeAsync("reset: unknown employee", () => queries.AddAdministratorResetAsync(unknown, null, administrator, "unknown employee"));
        await snapshot.AddOutcomeAsync("reset: null comments", () => queries.AddAdministratorResetAsync(employee, null, administrator, null!));
    }

    private static async Task MarkTodaysPasswordChangeAsync(ResultSnapshot snapshot)
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new LoginActivityQueries(db.Dapper, db.Context);
        var (employee, administrator, before) = await InputsAsync(db);
        var other = (await db.QueryAsync<int>(
            "SELECT TOP (1) [emp_id] FROM [dbo].[employee] WHERE [active_ind] = 'Y' AND [emp_id] > 0 AND [emp_id] <> @employee ORDER BY [emp_id] DESC;", new { employee })).Single();
        var inactive = (await db.QueryAsync<int>(
            "SELECT TOP (1) [emp_id] FROM [dbo].[employee] WHERE [active_ind] <> 'Y' AND [emp_id] > 0 ORDER BY [emp_id] DESC;")).Single();

        snapshot.Add("mark: nothing today", await queries.MarkTodaysPasswordChangeAsResetAsync(employee, administrator));

        // Test rows (in the rolled-back transaction): password changes of today, yesterday, with an error, already reset.
        const string insert =
            "INSERT INTO [dbo].[emp_login_activity] ([emp_id], [last_login_dt], [ip_address], [changed_pw], [forgot_pw], [successful_login], " +
            "[last_update_userid], [last_update_dt], [activity_error], [comments], [reset_pw_by_admin]) " +
            "VALUES (@id, @when, 'test', 'Y', 'N', 'Y', @id, GETDATE(), @error, NULL, @reset);";
        async Task Add(int id, DateTime when, string error, string? reset) =>
            await db.Dapper.ExecuteAsync(insert, new { id, when, error, reset });

        var today = DateTime.Today;
        await Add(employee, today.AddDays(-1).AddHours(12), "N", null);
        snapshot.Add("mark: only yesterday", await queries.MarkTodaysPasswordChangeAsResetAsync(employee, administrator));
        await Add(employee, DateTime.Now, "Y", null);
        snapshot.Add("mark: only an error today", await queries.MarkTodaysPasswordChangeAsResetAsync(employee, administrator));
        await Add(employee, DateTime.Now, "N", "Y");
        snapshot.Add("mark: only an already reset change today", await queries.MarkTodaysPasswordChangeAsResetAsync(employee, administrator));
        await Add(employee, DateTime.Now, "N", "N");
        await Add(employee, DateTime.Now, "N", null);
        await Add(other, DateTime.Now, "N", null);
        await Add(inactive, DateTime.Now, "N", null);
        snapshot.Add("mark: two changes today", await queries.MarkTodaysPasswordChangeAsResetAsync(employee, administrator));
        snapshot.Add("mark: rows after the first mark", await NewRowsAsync(db, before));
        snapshot.Add("mark: second time", await queries.MarkTodaysPasswordChangeAsResetAsync(employee, administrator));
        snapshot.Add("mark: third time", await queries.MarkTodaysPasswordChangeAsResetAsync(employee, administrator));
        snapshot.Add("mark: inactive employee", await queries.MarkTodaysPasswordChangeAsResetAsync(inactive, administrator));
        snapshot.Add("mark: unknown employee", await queries.MarkTodaysPasswordChangeAsResetAsync(-1, administrator));
        snapshot.Add("mark: rows at the end", await NewRowsAsync(db, before));
    }
}
