using Acuative.InsideEdge.Application.Setup.Scheduling.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Scheduling.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// The writes of the Shift Template screen (the statements of usp_ShiftTemplate_Save) against a local copy of the legacy
/// database, each scenario in its own rolled-back transaction: the outcome of every call and the rows read back after it.
/// SetArsValidIndicatorAsync is left out on purpose: it updates dbo.employee, whose enabled CLR trigger trc_employee_v2
/// (assembly Sched360DBv2, EXTERNAL_ACCESS) may reach outside the database, which a rollback cannot undo.
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class ShiftTemplateQueriesWriteDatabaseTests
{
    private const string ParameterColumns =
        "[emp_id], [travel_to_hrs], [travel_from_hrs], [travel_max_hrs], [start_time], [end_time], [snap_time_hrs], [cost_km], " +
        "[cost_hrs], [cost_ot], [last_update_userid], [last_update_dt], [curr_timestamp], [alt_travel_to_hrs], [ot_hrs]";

    private const string TemplateColumns =
        "[emp_id], [sched_start_dt], [sched_end_dt], [recurrence], [start_time], [end_time], [travel_to_hrs], [travel_from_hrs], " +
        "[travel_max_hrs], [snap_time_hrs], [cost_km], [cost_hrs], [cost_ot], [last_update_userid], [last_update_dt], " +
        "[curr_timestamp], [alt_travel_to_hrs], [ot_hrs]";

    private static readonly ShiftParameterValues Parameter = new(1.25m, 2.5m, 3.75m, 0.5m, "08:00", "17:30", 0.25m, 0.45m, 55.5m, 80.25m, 8m);

    private static readonly ShiftTemplateValues Template = new(
        new DateTime(2031, 1, 6), new DateTime(2031, 12, 26), "MON", "07:00", "15:30", 1m, 1.5m, 2m, 0.25m, 0.4m, 60m, 90m, 0.75m, 7.5m);

    [LocalDatabaseFact]
    public async Task Shift_template_writes_have_the_recorded_outcomes()
    {
        var snapshot = new ResultSnapshot("ShiftTemplateQueriesWrites");

        // ---- Parameters ----

        // Insert, update with the current rowversion, then with the stale one, on an employee without parameters.
        await using (var db = await LocalDatabase.OpenAsync())
        {
            var queries = new ShiftTemplateQueries(db.Context);
            var (employeeId, userId) = await NewParameterEmployeeAsync(db);
            await snapshot.AddOutcomeAsync("parameter insert", () => queries.InsertParameterAsync(employeeId, Parameter, userId));
            snapshot.Add("parameter insert: row", await ReadParameterAsync(db, employeeId));
            snapshot.Add("parameter insert: read through the query", Stable(await queries.FindParameterAsync(employeeId)));

            var first = await RowVersionAsync(db, "SELECT [curr_timestamp] FROM [dbo].[emp_shift_param] WHERE [emp_id] = @employeeId", new { employeeId });
            var changed = Parameter with { StartTime = "06:15", EndTime = "14:45", TravelMaxHours = 9.99m, CostOvertime = 0m };
            await snapshot.AddOutcomeAsync("parameter update", () => queries.UpdateParameterAsync(employeeId, changed, first, userId));
            snapshot.Add("parameter update: row", await ReadParameterAsync(db, employeeId));
            await snapshot.AddOutcomeAsync("parameter update with a stale rowversion", () => queries.UpdateParameterAsync(employeeId, Parameter, first, userId));
            snapshot.Add("parameter update with a stale rowversion: row", await ReadParameterAsync(db, employeeId));
        }

        // Insert for an employee who already has parameters (duplicate key), and an update of that row.
        await using (var db = await LocalDatabase.OpenAsync())
        {
            var queries = new ShiftTemplateQueries(db.Context);
            var ids = await db.QueryAsync<int>("SELECT TOP (2) [emp_id] FROM [dbo].[emp_shift_param] ORDER BY [emp_id];");
            var (employeeId, neighbour) = (ids[0], ids[1]);
            var userId = await UserAsync(db);
            await snapshot.AddOutcomeAsync("parameter insert of an existing employee", () => queries.InsertParameterAsync(employeeId, Parameter, userId));
            snapshot.Add("parameter insert of an existing employee: row", await ReadParameterAsync(db, employeeId));

            var version = await RowVersionAsync(db, "SELECT [curr_timestamp] FROM [dbo].[emp_shift_param] WHERE [emp_id] = @employeeId", new { employeeId });
            await snapshot.AddOutcomeAsync("parameter update of an existing row", () => queries.UpdateParameterAsync(employeeId, Parameter, version, userId));
            snapshot.Add("parameter update of an existing row: row", await ReadParameterAsync(db, employeeId));
            snapshot.Add("parameter update of an existing row: neighbour", await ReadParameterAsync(db, neighbour));
            await snapshot.AddOutcomeAsync("parameter update with the rowversion of another employee", () => queries.UpdateParameterAsync(neighbour, Parameter, version, userId));
            snapshot.Add("parameter update with the rowversion of another employee: neighbour", await ReadParameterAsync(db, neighbour));
        }

        // Unknown employee: the foreign key on insert, no row on update.
        await using (var db = await LocalDatabase.OpenAsync())
        {
            var queries = new ShiftTemplateQueries(db.Context);
            var unknown = await UnknownEmployeeAsync(db);
            var userId = await UserAsync(db);
            await snapshot.AddOutcomeAsync("parameter insert of an unknown employee", () => queries.InsertParameterAsync(unknown, Parameter, userId));
            await snapshot.AddOutcomeAsync("parameter update of an unknown employee", () => queries.UpdateParameterAsync(unknown, Parameter, new byte[8], userId));
            snapshot.Add("parameter of an unknown employee: rows", await ReadParameterAsync(db, unknown));
        }

        // Values that need padding, truncation or rounding, nulls, and values out of range: one transaction each.
        var parameterCases = new (string Name, ShiftParameterValues Values)[]
        {
            ("short times", Parameter with { StartTime = "8:00", EndTime = "9" }),
            ("empty times", Parameter with { StartTime = string.Empty, EndTime = string.Empty }),
            ("times with spaces", Parameter with { StartTime = " 8:00", EndTime = "09:00 " }),
            ("long times", Parameter with { StartTime = "08:00:00", EndTime = "17:30:59" }),
            ("null start time", Parameter with { StartTime = null! }),
            ("null end time", Parameter with { EndTime = null! }),
            ("zero values", new ShiftParameterValues(0m, 0m, 0m, 0m, "00:00", "00:00", 0m, 0m, 0m, 0m, 0m)),
            ("negative values", Parameter with { TravelFromHours = -1.5m, CostPerKm = -0.01m }),
            ("maximum values", Parameter with { TravelToHours = 99999.99m, OvertimeHours = 99999.99m }),
            ("values with three decimals", Parameter with { TravelToHours = 1.235m, CostPerHour = 12345.678m, SnapTimeHours = 0.005m }),
            ("values with many decimals", Parameter with { CostOvertime = 1.23456789012345m }),
            ("values too large", Parameter with { CostPerHour = 100000m }),
        };
        foreach (var (name, values) in parameterCases)
        {
            await using var db = await LocalDatabase.OpenAsync();
            var queries = new ShiftTemplateQueries(db.Context);
            var (employeeId, userId) = await NewParameterEmployeeAsync(db);
            await snapshot.AddOutcomeAsync($"parameter insert with {name}", () => queries.InsertParameterAsync(employeeId, values, userId));
            snapshot.Add($"parameter insert with {name}: row", await ReadParameterAsync(db, employeeId));
            snapshot.Add($"parameter insert with {name}: read through the query", Stable(await queries.FindParameterAsync(employeeId)));

            var existing = (await db.QueryAsync<int>("SELECT TOP (1) [emp_id] FROM [dbo].[emp_shift_param] WHERE [emp_id] <> @employeeId ORDER BY [emp_id] DESC;", new { employeeId }))[0];
            var version = await RowVersionAsync(db, "SELECT [curr_timestamp] FROM [dbo].[emp_shift_param] WHERE [emp_id] = @existing", new { existing });
            await snapshot.AddOutcomeAsync($"parameter update with {name}", () => queries.UpdateParameterAsync(existing, values, version, userId));
            snapshot.Add($"parameter update with {name}: row", await ReadParameterAsync(db, existing));
        }

        // ---- Templates ----

        // Insert, update, stale update, end, stale end, on an employee with a template history.
        await using (var db = await LocalDatabase.OpenAsync())
        {
            var queries = new ShiftTemplateQueries(db.Context);
            var employeeId = await TemplateEmployeeAsync(db);
            var userId = await UserAsync(db);
            var before = await CountTemplatesAsync(db, employeeId);

            var templateId = 0;
            await snapshot.AddOutcomeAsync("template insert", async () => (templateId = await queries.InsertTemplateAsync(employeeId, Template, userId)) > 0);
            snapshot.Add("template insert: row", await ReadTemplateAsync(db, templateId));
            snapshot.Add("template insert: templates added", await CountTemplatesAsync(db, employeeId) - before);
            snapshot.Add("template insert: id is the newest", (await db.QueryAsync<int>("SELECT MAX([emp_shift_id]) FROM [dbo].[emp_shift_template];"))[0] == templateId);
            snapshot.Add("template insert: read through the query", (await queries.GetTemplatesAsync(employeeId))
                .Where(t => t.TemplateId == templateId).Select(t => Stable(t with { TemplateId = 0 })).ToList());

            var first = await TemplateVersionAsync(db, templateId);
            var changed = Template with { StartDate = new DateTime(2031, 2, 3, 14, 35, 10), EndDate = new DateTime(2032, 1, 1, 23, 59, 59), Recurrence = "FRI", CostPerKm = 1.11m };
            await snapshot.AddOutcomeAsync("template update", () => queries.UpdateTemplateAsync(employeeId, templateId, changed, first, userId));
            snapshot.Add("template update: row", await ReadTemplateAsync(db, templateId));
            await snapshot.AddOutcomeAsync("template update with a stale rowversion", () => queries.UpdateTemplateAsync(employeeId, templateId, Template, first, userId));
            snapshot.Add("template update with a stale rowversion: row", await ReadTemplateAsync(db, templateId));

            var second = await TemplateVersionAsync(db, templateId);
            await snapshot.AddOutcomeAsync("template end", () => queries.EndTemplateAsync(employeeId, templateId, new DateTime(2031, 6, 30, 18, 45, 0), second, userId));
            snapshot.Add("template end: row", await ReadTemplateAsync(db, templateId));
            await snapshot.AddOutcomeAsync("template end with a stale rowversion", () => queries.EndTemplateAsync(employeeId, templateId, new DateTime(2031, 7, 31), second, userId));
            snapshot.Add("template end with a stale rowversion: row", await ReadTemplateAsync(db, templateId));

            var third = await TemplateVersionAsync(db, templateId);
            await snapshot.AddOutcomeAsync("template end before its start", () => queries.EndTemplateAsync(employeeId, templateId, new DateTime(2020, 1, 1), third, userId));
            snapshot.Add("template end before its start: row", await ReadTemplateAsync(db, templateId));
        }

        // Update and end of an existing template: the neighbour row of the same employee must not change; the wrong
        // employee, an unknown template and the rowversion of another row change nothing.
        await using (var db = await LocalDatabase.OpenAsync())
        {
            var queries = new ShiftTemplateQueries(db.Context);
            var employeeId = await TemplateEmployeeAsync(db);
            var userId = await UserAsync(db);
            var ids = await db.QueryAsync<int>("SELECT TOP (2) [emp_shift_id] FROM [dbo].[emp_shift_template] WHERE [emp_id] = @employeeId ORDER BY [emp_shift_id];", new { employeeId });
            var (templateId, neighbour) = (ids[0], ids[1]);
            var other = (await db.QueryAsync<int>("SELECT TOP (1) [emp_id] FROM [dbo].[employee] WHERE [emp_id] <> @employeeId ORDER BY [emp_id];", new { employeeId }))[0];
            var unknownTemplate = (await db.QueryAsync<int>("SELECT MAX([emp_shift_id]) + 1000 FROM [dbo].[emp_shift_template];"))[0];

            var version = await TemplateVersionAsync(db, templateId);
            var neighbourVersion = await TemplateVersionAsync(db, neighbour);
            await snapshot.AddOutcomeAsync("existing template update of another employee", () => queries.UpdateTemplateAsync(other, templateId, Template, version, userId));
            await snapshot.AddOutcomeAsync("existing template end of another employee", () => queries.EndTemplateAsync(other, templateId, Template.EndDate, version, userId));
            await snapshot.AddOutcomeAsync("unknown template update", () => queries.UpdateTemplateAsync(employeeId, unknownTemplate, Template, version, userId));
            await snapshot.AddOutcomeAsync("unknown template end", () => queries.EndTemplateAsync(employeeId, unknownTemplate, Template.EndDate, version, userId));
            await snapshot.AddOutcomeAsync("existing template update with the rowversion of its neighbour", () => queries.UpdateTemplateAsync(employeeId, templateId, Template, neighbourVersion, userId));
            snapshot.Add("existing template after the refused changes: row", await ReadTemplateAsync(db, templateId));

            await snapshot.AddOutcomeAsync("existing template update", () => queries.UpdateTemplateAsync(employeeId, templateId, Template, version, userId));
            snapshot.Add("existing template update: row", await ReadTemplateAsync(db, templateId));
            snapshot.Add("existing template update: neighbour", await ReadTemplateAsync(db, neighbour));
            await snapshot.AddOutcomeAsync("existing template end", () => queries.EndTemplateAsync(employeeId, neighbour, new DateTime(2031, 3, 15), neighbourVersion, userId));
            snapshot.Add("existing template end: row", await ReadTemplateAsync(db, neighbour));
            snapshot.Add("existing template end: the updated row", await ReadTemplateAsync(db, templateId));
        }

        // Unknown employee: the foreign key.
        await using (var db = await LocalDatabase.OpenAsync())
        {
            var queries = new ShiftTemplateQueries(db.Context);
            var unknown = await UnknownEmployeeAsync(db);
            var userId = await UserAsync(db);
            var total = await db.QueryAsync<int>("SELECT COUNT(*) FROM [dbo].[emp_shift_template];");
            await snapshot.AddOutcomeAsync("template insert of an unknown employee", async () => await queries.InsertTemplateAsync(unknown, Template, userId) > 0);
            snapshot.Add("template insert of an unknown employee: templates added",
                (await db.QueryAsync<int>("SELECT COUNT(*) FROM [dbo].[emp_shift_template];"))[0] - total[0]);
        }

        // Values that need padding, truncation, rounding or a date only, nulls, and values out of range.
        var templateCases = new (string Name, ShiftTemplateValues Values)[]
        {
            ("dates with a time", Template with { StartDate = new DateTime(2031, 1, 6, 23, 59, 59), EndDate = new DateTime(2031, 12, 26, 0, 0, 31) }),
            ("an end before the start", Template with { StartDate = new DateTime(2031, 12, 26), EndDate = new DateTime(2031, 1, 6) }),
            ("the largest small date", Template with { EndDate = new DateTime(2079, 6, 6) }),
            ("an end after the largest small date", Template with { EndDate = new DateTime(2079, 6, 7) }),
            ("an end in 9999", Template with { EndDate = new DateTime(9999, 12, 31) }),
            ("a start before 1900", Template with { StartDate = new DateTime(1899, 12, 31) }),
            ("the smallest date", Template with { StartDate = DateTime.MinValue }),
            ("a short recurrence", Template with { Recurrence = "W" }),
            ("an unknown recurrence", Template with { Recurrence = "XYZ" }),
            ("a lower case recurrence", Template with { Recurrence = "mon" }),
            ("a long recurrence", Template with { Recurrence = "MONDAY" }),
            ("an empty recurrence", Template with { Recurrence = string.Empty }),
            ("a null recurrence", Template with { Recurrence = null! }),
            ("short times", Template with { StartTime = "7:00", EndTime = "9" }),
            ("long times", Template with { StartTime = "07:00:00", EndTime = "15:30:59" }),
            ("a null start time", Template with { StartTime = null! }),
            ("a null end time", Template with { EndTime = null! }),
            ("values with three decimals", Template with { TravelToHours = 1.235m, CostPerHour = 12345.678m, SnapTimeHours = 0.005m }),
            ("maximum values", Template with { CostOvertime = 99999.99m, AlternateTravelToHours = -99999.99m }),
            ("values too large", Template with { OvertimeHours = 100000m }),
        };
        foreach (var (name, values) in templateCases)
        {
            await using var db = await LocalDatabase.OpenAsync();
            var queries = new ShiftTemplateQueries(db.Context);
            var employeeId = await TemplateEmployeeAsync(db);
            var userId = await UserAsync(db);
            var templateId = 0;
            await snapshot.AddOutcomeAsync($"template insert with {name}", async () => (templateId = await queries.InsertTemplateAsync(employeeId, values, userId)) > 0);
            snapshot.Add($"template insert with {name}: row", await ReadTemplateAsync(db, templateId));

            var existing = (await db.QueryAsync<int>("SELECT MIN([emp_shift_id]) FROM [dbo].[emp_shift_template] WHERE [emp_id] = @employeeId;", new { employeeId }))[0];
            var version = await TemplateVersionAsync(db, existing);
            await snapshot.AddOutcomeAsync($"template update with {name}", () => queries.UpdateTemplateAsync(employeeId, existing, values, version, userId));
            snapshot.Add($"template update with {name}: row", await ReadTemplateAsync(db, existing));
            var next = await TemplateVersionAsync(db, existing);
            await snapshot.AddOutcomeAsync($"template end with the end of {name}", () => queries.EndTemplateAsync(employeeId, existing, values.EndDate, next, userId));
            snapshot.Add($"template end with the end of {name}: row", await ReadTemplateAsync(db, existing));
        }

        snapshot.Verify();
    }

    /// <summary>An employee without shift parameters (the highest id, proven absent by the lookup) and a user.</summary>
    private static async Task<(int EmployeeId, int UserId)> NewParameterEmployeeAsync(LocalDatabase db)
    {
        var employeeId = (await db.QueryAsync<int>(
            "SELECT TOP (1) e.[emp_id] FROM [dbo].[employee] e WHERE NOT EXISTS (SELECT 1 FROM [dbo].[emp_shift_param] p WHERE p.[emp_id] = e.[emp_id]) ORDER BY e.[emp_id] DESC;"))[0];
        return (employeeId, await UserAsync(db));
    }

    /// <summary>The employee with the most shift templates (ties by id).</summary>
    private static async Task<int> TemplateEmployeeAsync(LocalDatabase db) =>
        (await db.QueryAsync<int>("SELECT TOP (1) [emp_id] FROM [dbo].[emp_shift_template] GROUP BY [emp_id] ORDER BY COUNT(*) DESC, [emp_id];"))[0];

    private static async Task<int> UserAsync(LocalDatabase db) =>
        (await db.QueryAsync<int>("SELECT TOP (1) [emp_id] FROM [dbo].[employee] WHERE [active_ind] = 'Y' ORDER BY [emp_id];"))[0];

    private static async Task<int> UnknownEmployeeAsync(LocalDatabase db)
    {
        var unknown = (await db.QueryAsync<int>("SELECT MAX([emp_id]) + 1000 FROM [dbo].[employee];"))[0];
        Assert.Empty(await db.QueryAsync<int>("SELECT [emp_id] FROM [dbo].[employee] WHERE [emp_id] = @unknown;", new { unknown }));
        return unknown;
    }

    private static async Task<byte[]> RowVersionAsync(LocalDatabase db, string sql, object parameters) =>
        (await db.QueryAsync<byte[]>(sql, parameters))[0];

    private static Task<byte[]> TemplateVersionAsync(LocalDatabase db, int templateId) =>
        RowVersionAsync(db, "SELECT [curr_timestamp] FROM [dbo].[emp_shift_template] WHERE [emp_shift_id] = @templateId", new { templateId });

    private static async Task<int> CountTemplatesAsync(LocalDatabase db, int employeeId) =>
        (await db.QueryAsync<int>("SELECT COUNT(*) FROM [dbo].[emp_shift_template] WHERE [emp_id] = @employeeId;", new { employeeId }))[0];

    private static Task<IReadOnlyList<SortedDictionary<string, object?>>> ReadParameterAsync(LocalDatabase db, int employeeId) =>
        db.ReadRowsAsync($"SELECT {ParameterColumns} FROM [dbo].[emp_shift_param] WHERE [emp_id] = @employeeId;", new { employeeId });

    private static Task<IReadOnlyList<SortedDictionary<string, object?>>> ReadTemplateAsync(LocalDatabase db, int templateId) =>
        db.ReadRowsAsync($"SELECT {TemplateColumns} FROM [dbo].[emp_shift_template] WHERE [emp_shift_id] = @templateId;", new { templateId });

    /// <summary>A read result without its run-dependent values (rowversion, current-time stamp).</summary>
    private static object? Stable(ShiftParameterDto? parameter) =>
        parameter is null ? null : parameter with { RowVersion = [], LastUpdateDate = Recent(parameter.LastUpdateDate) };

    private static ShiftTemplateRowDto Stable(ShiftTemplateRowDto row) => row with { RowVersion = [], LastUpdateDate = Recent(row.LastUpdateDate) };

    private static DateTime Recent(DateTime date) => date > DateTime.Now.AddMinutes(-15) ? DateTime.MinValue : date;
}
