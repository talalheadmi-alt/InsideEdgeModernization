using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// The quota and quota percentage writes of the Employee Sales Quota screen against the local database, each scenario in
/// its own transaction that is rolled back. UpdateCommissionPayableAsync is not run: dbo.employee carries the enabled
/// EXTERNAL_ACCESS CLR trigger trc_employee_v2, which may reach outside the database.
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class EmployeeSalesQuotaQueriesWriteDatabaseTests
{
    private const string QuotaColumns =
        "[emp_id], [effective_dt], [quota_amt], [last_update_userid], [last_update_dt], [service_old_client_mult], [service_growth_mult], " +
        "[service_new_client_mult], [maint_vnet_mult], [maint_vnet_plus_mult], [maint_old_client_mult], [maint_growth_mult], [maint_new_client_mult]";

    private const string PercentageColumns =
        "[emp_id], [min_pct_value], [max_pct_value], [dollar_per_percentage_point], [effective_dt], [last_update_userid], [last_update_dt]";

    private static readonly DateTime NewDate = new(2078, 1, 1);

    [LocalDatabaseFact]
    public async Task Employee_sales_quota_writes_have_the_recorded_effects()
    {
        var snapshot = new ResultSnapshot("EmployeeSalesQuotaQueriesWrites");

        await QuotaLifecycleAsync(snapshot);
        await QuotaEdgeValuesAsync(snapshot);
        await QuotaGuardsAsync(snapshot);
        await PercentageLifecycleAsync(snapshot);
        await PercentageEdgeValuesAsync(snapshot);

        snapshot.Verify();
    }

    private static async Task<(int Employee, int User)> InputsAsync(LocalDatabase db)
    {
        var employee = (await db.QueryAsync<int>(
            "SELECT TOP (1) [emp_id] FROM [dbo].[emp_quota_setup] GROUP BY [emp_id] ORDER BY COUNT(*) DESC, [emp_id];")).Single();
        var user = (await db.QueryAsync<int>("SELECT TOP (1) [emp_id] FROM [dbo].[employee] WHERE [active_ind] = 'Y' ORDER BY [emp_id];")).Single();
        Assert.Equal(0, (await db.QueryAsync<int>(
            "SELECT COUNT(*) FROM [dbo].[emp_quota_setup] WHERE [effective_dt] >= @from;", new { from = NewDate.AddDays(-1) })).Single());
        return (employee, user);
    }

    private static Task<IReadOnlyList<SortedDictionary<string, object?>>> QuotasAsync(LocalDatabase db, int employeeId) =>
        db.ReadRowsAsync($"SELECT {QuotaColumns} FROM [dbo].[emp_quota_setup] WHERE [emp_id] = @employeeId ORDER BY [effective_dt];", new { employeeId });

    private static Task<IReadOnlyList<SortedDictionary<string, object?>>> PercentagesAsync(LocalDatabase db, int employeeId) =>
        db.ReadRowsAsync(
            $"SELECT {PercentageColumns} FROM [dbo].[emp_quota_percentages] WHERE [emp_id] = @employeeId ORDER BY [min_pct_value], [max_pct_value], [dollar_per_percentage_point];",
            new { employeeId });

    private static async Task<byte[]> QuotaVersionAsync(LocalDatabase db, int employeeId, DateTime effectiveDate) =>
        (await db.QueryAsync<byte[]>(
            "SELECT [curr_timestamp] FROM [dbo].[emp_quota_setup] WHERE [emp_id] = @employeeId AND [effective_dt] = @effectiveDate;",
            new { employeeId, effectiveDate })).Single();

    private static async Task<byte[]> PercentageVersionAsync(LocalDatabase db, int employeeId, decimal minimum) =>
        (await db.QueryAsync<byte[]>(
            "SELECT [curr_timestamp] FROM [dbo].[emp_quota_percentages] WHERE [emp_id] = @employeeId AND [min_pct_value] = @minimum;",
            new { employeeId, minimum })).Single();

    private static async Task QuotaLifecycleAsync(ResultSnapshot snapshot)
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new EmployeeSalesQuotaQueries(db.Dapper, db.Context);
        var (employee, user) = await InputsAsync(db);
        var neighbour = (await db.QueryAsync<int>(
            "SELECT TOP (1) [emp_id] FROM [dbo].[emp_quota_setup] WHERE [emp_id] <> @employee ORDER BY [emp_id];", new { employee })).Single();

        snapshot.Add("quota: rows before", await QuotasAsync(db, employee));
        await snapshot.AddOutcomeAsync("quota: insert", () => queries.InsertQuotaAsync(employee, NewDate, 12345.67m, user));
        snapshot.Add("quota: rows after insert", await QuotasAsync(db, employee));
        await snapshot.AddOutcomeAsync("quota: insert duplicate", () => queries.InsertQuotaAsync(employee, NewDate, 1m, user));
        snapshot.Add("quota: rows after duplicate", await QuotasAsync(db, employee));

        var version = await QuotaVersionAsync(db, employee, NewDate);
        var stale = (byte[])version.Clone();
        stale[^1] ^= 0xFF;
        await snapshot.AddOutcomeAsync("quota: delete with a stale row version", () => queries.DeleteQuotaAsync(employee, NewDate, stale));
        await snapshot.AddOutcomeAsync("quota: delete with an empty row version", () => queries.DeleteQuotaAsync(employee, NewDate, []));
        await snapshot.AddOutcomeAsync("quota: delete of another day", () => queries.DeleteQuotaAsync(employee, NewDate.AddDays(1), version));
        await snapshot.AddOutcomeAsync("quota: delete of another employee", () => queries.DeleteQuotaAsync(neighbour, NewDate, version));
        snapshot.Add("quota: rows after refused deletes", await QuotasAsync(db, employee));
        await snapshot.AddOutcomeAsync("quota: delete", () => queries.DeleteQuotaAsync(employee, NewDate, version));
        snapshot.Add("quota: rows after delete", await QuotasAsync(db, employee));
        await snapshot.AddOutcomeAsync("quota: delete again", () => queries.DeleteQuotaAsync(employee, NewDate, version));

        var existing = (await db.QueryAsync<DateTime>(
            "SELECT MIN([effective_dt]) FROM [dbo].[emp_quota_setup] WHERE [emp_id] = @employee;", new { employee })).Single();
        await snapshot.AddOutcomeAsync("quota: delete an existing row", async () =>
            await queries.DeleteQuotaAsync(employee, existing, await QuotaVersionAsync(db, employee, existing)));
        snapshot.Add("quota: rows after deleting an existing row", await QuotasAsync(db, employee));
        snapshot.Add("quota: neighbour rows", await QuotasAsync(db, neighbour));
    }

    private static async Task QuotaEdgeValuesAsync(ResultSnapshot snapshot)
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new EmployeeSalesQuotaQueries(db.Dapper, db.Context);
        var (employee, user) = await InputsAsync(db);

        var withTime = NewDate.AddDays(10).AddHours(10).AddMinutes(30).AddSeconds(45).AddMilliseconds(500);
        await snapshot.AddOutcomeAsync("quota edge: insert a date with a time", () => queries.InsertQuotaAsync(employee, withTime, 0m, user));
        await snapshot.AddOutcomeAsync("quota edge: insert three decimals", () => queries.InsertQuotaAsync(employee, NewDate.AddDays(11), 1.005m, user));
        await snapshot.AddOutcomeAsync("quota edge: insert four decimals", () => queries.InsertQuotaAsync(employee, NewDate.AddDays(12), 2.9999m, user));
        await snapshot.AddOutcomeAsync("quota edge: insert a negative amount", () => queries.InsertQuotaAsync(employee, NewDate.AddDays(13), -50.5m, user));
        await snapshot.AddOutcomeAsync("quota edge: insert the largest amount", () => queries.InsertQuotaAsync(employee, NewDate.AddDays(14), 99999999999.99m, user));
        await snapshot.AddOutcomeAsync("quota edge: insert an amount too large", () => queries.InsertQuotaAsync(employee, NewDate.AddDays(15), 100000000000m, user));
        await snapshot.AddOutcomeAsync("quota edge: insert a date past smalldatetime", () => queries.InsertQuotaAsync(employee, new DateTime(2090, 1, 1), 1m, user));
        await snapshot.AddOutcomeAsync("quota edge: insert a date before smalldatetime", () => queries.InsertQuotaAsync(employee, new DateTime(1890, 1, 1), 1m, user));
        await snapshot.AddOutcomeAsync("quota edge: insert with an unknown user", () => queries.InsertQuotaAsync(employee, NewDate.AddDays(16), 1m, -1));
        snapshot.Add("quota edge: rows", await QuotasAsync(db, employee));

        var stored = (await db.QueryAsync<DateTime>(
            "SELECT [effective_dt] FROM [dbo].[emp_quota_setup] WHERE [emp_id] = @employee AND [effective_dt] >= @day AND [effective_dt] < @next;",
            new { employee, day = withTime.Date, next = withTime.Date.AddDays(1) })).Single();
        var version = await QuotaVersionAsync(db, employee, stored);
        await snapshot.AddOutcomeAsync("quota edge: delete by the date with its time as sent", () => queries.DeleteQuotaAsync(employee, withTime, version));
        await snapshot.AddOutcomeAsync("quota edge: delete by the date as stored", () => queries.DeleteQuotaAsync(employee, stored, version));
        snapshot.Add("quota edge: rows after deletes", await QuotasAsync(db, employee));
    }

    private static async Task QuotaGuardsAsync(ResultSnapshot snapshot)
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new EmployeeSalesQuotaQueries(db.Dapper, db.Context);
        var (_, user) = await InputsAsync(db);
        var unknown = (await db.QueryAsync<int>(
            "SELECT MAX([emp_id]) + 1000 FROM [dbo].[employee];")).Single();
        Assert.Equal(0, (await db.QueryAsync<int>(
            "SELECT COUNT(*) FROM [dbo].[emp_quota_percentages] WHERE [emp_id] = @unknown;", new { unknown })).Single());

        await snapshot.AddOutcomeAsync("quota guard: insert for an unknown employee", () => queries.InsertQuotaAsync(unknown, NewDate, 1m, user));
        snapshot.Add("quota guard: rows of the unknown employee", await QuotasAsync(db, unknown));
        await snapshot.AddOutcomeAsync("quota guard: delete for an unknown employee", () => queries.DeleteQuotaAsync(unknown, NewDate, new byte[8]));
        await snapshot.AddOutcomeAsync("percentage guard: insert for an unknown employee", () =>
            queries.InsertPercentageAsync(unknown, new SalesQuotaPercentageValues(1m, 2m, 3m, NewDate), user));
        snapshot.Add("percentage guard: rows of the unknown employee", await PercentagesAsync(db, unknown));
        await snapshot.AddOutcomeAsync("percentage guard: insert with null values", () => queries.InsertPercentageAsync(unknown, null!, user));
        await snapshot.AddOutcomeAsync("percentage guard: delete with a null key", () => queries.DeletePercentageAsync(unknown, null!, new byte[8]));
    }

    private static async Task PercentageLifecycleAsync(ResultSnapshot snapshot)
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new EmployeeSalesQuotaQueries(db.Dapper, db.Context);
        var (_, user) = await InputsAsync(db);
        var employee = (await db.QueryAsync<int>(
            "SELECT TOP (1) [emp_id] FROM [dbo].[emp_quota_percentages] WHERE [emp_id] > 0 GROUP BY [emp_id] ORDER BY COUNT(*) DESC, [emp_id];")).Single();
        var neighbour = (await db.QueryAsync<int>(
            "SELECT TOP (1) [emp_id] FROM [dbo].[emp_quota_percentages] WHERE [emp_id] <> @employee ORDER BY [emp_id] DESC;", new { employee })).Single();
        const decimal minimum = 99999.11m;
        Assert.Equal(0, (await db.QueryAsync<int>(
            "SELECT COUNT(*) FROM [dbo].[emp_quota_percentages] WHERE [min_pct_value] >= 99999;")).Single());

        snapshot.Add("percentage: rows before", await PercentagesAsync(db, employee));
        var values = new SalesQuotaPercentageValues(minimum, 99999.99m, 1500.25m, NewDate);
        await snapshot.AddOutcomeAsync("percentage: insert", () => queries.InsertPercentageAsync(employee, values, user));
        snapshot.Add("percentage: rows after insert", await PercentagesAsync(db, employee));
        await snapshot.AddOutcomeAsync("percentage: insert duplicate key, other date", () =>
            queries.InsertPercentageAsync(employee, values with { EffectiveDate = NewDate.AddDays(1) }, user));
        await snapshot.AddOutcomeAsync("percentage: insert same minimum, other maximum", () =>
            queries.InsertPercentageAsync(employee, values with { MaximumPercentage = 99999.98m }, user));
        snapshot.Add("percentage: rows after second inserts", await PercentagesAsync(db, employee));

        var version = (await db.QueryAsync<byte[]>(
            "SELECT [curr_timestamp] FROM [dbo].[emp_quota_percentages] WHERE [emp_id] = @employee AND [min_pct_value] = @minimum AND [max_pct_value] = 99999.99;",
            new { employee, minimum })).Single();
        var key = new QuotaPercentageKey(minimum, 99999.99m, 1500.25m);
        var stale = (byte[])version.Clone();
        stale[^1] ^= 0xFF;
        await snapshot.AddOutcomeAsync("percentage: delete with a stale row version", () => queries.DeletePercentageAsync(employee, key, stale));
        await snapshot.AddOutcomeAsync("percentage: delete with another dollar value", () =>
            queries.DeletePercentageAsync(employee, key with { DollarsPerPercentagePoint = 1500.26m }, version));
        await snapshot.AddOutcomeAsync("percentage: delete with another maximum", () =>
            queries.DeletePercentageAsync(employee, key with { MaximumPercentage = 99999.98m }, version));
        await snapshot.AddOutcomeAsync("percentage: delete of another employee", () => queries.DeletePercentageAsync(neighbour, key, version));
        await snapshot.AddOutcomeAsync("percentage: delete with a three-decimal key", () =>
            queries.DeletePercentageAsync(employee, key with { DollarsPerPercentagePoint = 1500.254m }, version));
        snapshot.Add("percentage: rows after refused deletes", await PercentagesAsync(db, employee));
        await snapshot.AddOutcomeAsync("percentage: delete again", () => queries.DeletePercentageAsync(employee, key, version));

        var first = (await db.QueryAsync<QuotaPercentageKey>(
            "SELECT TOP (1) [min_pct_value] AS MinimumPercentage, [max_pct_value] AS MaximumPercentage, [dollar_per_percentage_point] AS DollarsPerPercentagePoint " +
            "FROM [dbo].[emp_quota_percentages] WHERE [emp_id] = @employee ORDER BY [min_pct_value], [max_pct_value], [dollar_per_percentage_point];",
            new { employee })).Single();
        await snapshot.AddOutcomeAsync("percentage: delete an existing row", async () =>
            await queries.DeletePercentageAsync(employee, first, await PercentageVersionAsync(db, employee, first.MinimumPercentage)));
        snapshot.Add("percentage: rows after deleting an existing row", await PercentagesAsync(db, employee));
        snapshot.Add("percentage: neighbour rows", await PercentagesAsync(db, neighbour));
    }

    private static async Task PercentageEdgeValuesAsync(ResultSnapshot snapshot)
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new EmployeeSalesQuotaQueries(db.Dapper, db.Context);
        var (employee, user) = await InputsAsync(db);
        Assert.Equal(0, (await db.QueryAsync<int>(
            "SELECT COUNT(*) FROM [dbo].[emp_quota_percentages] WHERE [min_pct_value] >= 99990;")).Single());

        var withTime = NewDate.AddHours(23).AddMinutes(59).AddSeconds(45);
        await snapshot.AddOutcomeAsync("percentage edge: insert a date with a time", () =>
            queries.InsertPercentageAsync(employee, new SalesQuotaPercentageValues(99990.01m, 99990.02m, 1m, withTime), user));
        await snapshot.AddOutcomeAsync("percentage edge: insert three decimals", () =>
            queries.InsertPercentageAsync(employee, new SalesQuotaPercentageValues(99991.005m, 99991.015m, 2.555m, NewDate), user));
        await snapshot.AddOutcomeAsync("percentage edge: insert negative values", () =>
            queries.InsertPercentageAsync(employee, new SalesQuotaPercentageValues(99992m, -1m, -2.5m, NewDate), user));
        await snapshot.AddOutcomeAsync("percentage edge: insert the largest values", () =>
            queries.InsertPercentageAsync(employee, new SalesQuotaPercentageValues(99999999.99m, 99999999.99m, 99999999.99m, NewDate), user));
        await snapshot.AddOutcomeAsync("percentage edge: insert values too large", () =>
            queries.InsertPercentageAsync(employee, new SalesQuotaPercentageValues(100000000m, 1m, 1m, NewDate), user));
        await snapshot.AddOutcomeAsync("percentage edge: insert a date past smalldatetime", () =>
            queries.InsertPercentageAsync(employee, new SalesQuotaPercentageValues(99993m, 1m, 1m, new DateTime(2090, 1, 1)), user));
        await snapshot.AddOutcomeAsync("percentage edge: insert DateTime.MinValue", () =>
            queries.InsertPercentageAsync(employee, new SalesQuotaPercentageValues(99994m, 1m, 1m, DateTime.MinValue), user));
        snapshot.Add("percentage edge: rows", await PercentagesAsync(db, employee));

        await snapshot.AddOutcomeAsync("percentage edge: delete by three-decimal key as sent", async () =>
            await queries.DeletePercentageAsync(employee, new QuotaPercentageKey(99991.005m, 99991.015m, 2.555m), (await db.QueryAsync<byte[]>(
                "SELECT [curr_timestamp] FROM [dbo].[emp_quota_percentages] WHERE [emp_id] = @employee AND [min_pct_value] >= 99991 AND [min_pct_value] < 99992;",
                new { employee })).Single()));
        snapshot.Add("percentage edge: rows after delete", await PercentagesAsync(db, employee));
    }
}
