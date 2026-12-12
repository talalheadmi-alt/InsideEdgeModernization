using Acuative.InsideEdge.Application.Setup.Geography.Contracts;
using Acuative.InsideEdge.Application.Setup.Geography.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Geography.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// Every write of the Zip Code Assignment screen against a local copy of the legacy database: the outcome of each call and
/// the emp_zip rows read back afterwards, compared with what the same writes did before a change (see
/// <see cref="ResultSnapshot"/>). Each scenario runs in its own transaction, which is always rolled back.
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class ZipCodeAssignmentQueriesWriteDatabaseTests
{
    private const int UserId = 1;

    private const string ActiveTechnician =
        "e.[active_ind] = 'Y' AND e.[emp_last_name] <> '' AND EXISTS (SELECT 1 FROM [dbo].[emp_emp_type] t WHERE t.[emp_id] = e.[emp_id] AND t.[emp_type_cd] = 'TECH')";

    private const string RowColumns = "RTRIM([zip]) AS [zip], [state], [emp_id], [fips], [last_update_userid], [last_update_dt]";

    [LocalDatabaseFact]
    public async Task Zip_code_assignment_writes_do_what_they_did_before()
    {
        var snapshot = new ResultSnapshot("ZipCodeAssignmentQueriesWrites");
        Inputs inputs;
        await using (var db = await LocalDatabase.OpenAsync())
        {
            inputs = await Inputs.ReadAsync(db);
        }

        await AssignAsync(snapshot, inputs);
        await AssignMatchingAsync(snapshot, inputs);
        await ReassignAsync(snapshot, inputs);
        await EraseAsync(snapshot, inputs);
        await AddUnassignedAsync(snapshot, inputs);

        snapshot.Verify();
    }

    private static async Task AssignAsync(ResultSnapshot snapshot, Inputs inputs)
    {
        var holderRows = inputs.HolderRows;
        var unassigned = inputs.Unassigned[0];
        var multiple = inputs.MultipleRowZip;

        await Scenario(snapshot, "assign: unknown zip", async (db, queries, record) =>
        {
            await record("outcome", async () => await queries.AssignAsync("US", inputs.FreeTechnician, [unassigned with { EmployeeId = null }, new("00000", "TX", "48113", null)], UserId));
            await record("rows", () => Rows(db, [unassigned.Zip, "00000"]));
        });
        await Scenario(snapshot, "assign: zip with another fips", async (db, queries, record) =>
        {
            await record("outcome", async () => await queries.AssignAsync("US", inputs.FreeTechnician, [unassigned with { Fips = "00000" }], UserId));
        });
        await Scenario(snapshot, "assign: US zip without fips", async (db, queries, record) =>
        {
            await record("outcome", async () => await queries.AssignAsync("US", inputs.FreeTechnician, [unassigned with { Fips = null }], UserId));
        });
        await Scenario(snapshot, "assign: US zip as Canada", async (db, queries, record) =>
        {
            await record("outcome", async () => await queries.AssignAsync("CA", inputs.FreeTechnician, [unassigned], UserId));
        });
        await Scenario(snapshot, "assign: row read with an employee that no longer has it", async (db, queries, record) =>
        {
            await record("outcome", async () => await queries.AssignAsync("US", inputs.FreeTechnician, [holderRows[0] with { EmployeeId = inputs.SecondHolder }], UserId));
            await record("rows", () => Rows(db, [holderRows[0].Zip]));
        });
        await Scenario(snapshot, "assign: row read as unassigned that a technician has", async (db, queries, record) =>
        {
            await record("outcome", async () => await queries.AssignAsync("US", inputs.FreeTechnician, [holderRows[0] with { EmployeeId = null }], UserId));
        });
        await Scenario(snapshot, "assign: nothing", async (db, queries, record) =>
        {
            await record("outcome", async () => await queries.AssignAsync("US", inputs.FreeTechnician, [], UserId));
        });
        await Scenario(snapshot, "assign: move, add and take from a non-technician", async (db, queries, record) =>
        {
            var rows = new List<ZipCodeRow>
            {
                holderRows[0], holderRows[1], holderRows[1],
                unassigned with { EmployeeId = null }, unassigned with { EmployeeId = null },
                inputs.NonTechnicianRow,
                inputs.NonTechnicianRow with { EmployeeId = null },
            };
            rows.AddRange(multiple.Select(r => r with { EmployeeId = null }));
            await record("outcome", async () => await queries.AssignAsync("US", inputs.FreeTechnician, rows, UserId));
            await record("rows", () => Rows(db, [.. rows.Select(r => r.Zip).Distinct()]));
            await record("holder rows", () => EmployeeRows(db, inputs.Holder));
            await record("technician rows", () => EmployeeRows(db, inputs.FreeTechnician));
        });
        await Scenario(snapshot, "assign: zip the technician already has", async (db, queries, record) =>
        {
            await record("outcome", async () => await queries.AssignAsync("US", inputs.Holder, [holderRows[0]], UserId));
            await record("rows", () => Rows(db, [holderRows[0].Zip]));
        });
        await Scenario(snapshot, "assign: zip held by two employees", async (db, queries, record) =>
        {
            await record("setup", async () => await queries.AddUnassignedAsync("US", [unassigned with { EmployeeId = inputs.Holder }, unassigned with { EmployeeId = inputs.SecondHolder }], UserId));
            await record("rows after setup", () => Rows(db, [unassigned.Zip]));
            await record("outcome to a third", async () => await queries.AssignAsync(
                "US", inputs.FreeTechnician, [unassigned with { EmployeeId = inputs.Holder }, unassigned with { EmployeeId = inputs.SecondHolder }], UserId));
            await record("rows", () => Rows(db, [unassigned.Zip]));
        });
        await Scenario(snapshot, "assign: zip held by the technician and another", async (db, queries, record) =>
        {
            await record("setup", async () => await queries.AddUnassignedAsync("US", [unassigned with { EmployeeId = inputs.Holder }, unassigned with { EmployeeId = inputs.SecondHolder }], UserId));
            await record("outcome", async () => await queries.AssignAsync("US", inputs.Holder, [unassigned with { EmployeeId = inputs.SecondHolder }], UserId));
            await record("rows", () => Rows(db, [unassigned.Zip]));
        });
        await Scenario(snapshot, "assign: Canada", async (db, queries, record) =>
        {
            var rows = inputs.CanadaZips.Select(r => r with { EmployeeId = null }).ToList();
            await record("outcome", async () => await queries.AssignAsync("CA", inputs.FreeTechnician, rows, UserId));
            await record("rows", () => Rows(db, [.. rows.Select(r => r.Zip)]));
        });
        await Scenario(snapshot, "assign: Canada zip with fips", async (db, queries, record) =>
        {
            await record("outcome", async () => await queries.AssignAsync("CA", inputs.FreeTechnician, [inputs.CanadaZips[0] with { Fips = "00000" }], UserId));
        });
        await Scenario(snapshot, "assign: Canada zip in another province", async (db, queries, record) =>
        {
            await record("outcome", async () => await queries.AssignAsync("CA", inputs.FreeTechnician, [inputs.CanadaZips[0] with { State = "ON" }], UserId));
        });
        await Scenario(snapshot, "assign: unknown employee", async (db, queries, record) =>
        {
            await record("outcome", async () => await queries.AssignAsync("US", inputs.UnknownEmployee, [unassigned], UserId));
            await record("rows", () => Rows(db, [unassigned.Zip]));
        });
        await Scenario(snapshot, "assign: special characters", async (db, queries, record) =>
        {
            await record("outcome", async () => await queries.AssignAsync("US", inputs.FreeTechnician, [new("<'&\">", "T&", null, null)], UserId));
        });
    }

    private static async Task AssignMatchingAsync(ResultSnapshot snapshot, Inputs inputs)
    {
        var holderZips = inputs.HolderRows.Select(r => r.Zip).ToArray();
        var block = new ZipCodeCriteria("US", ZipAssignmentOption.ZipCodeBlock, [], [], [], [], inputs.BlockFrom, inputs.BlockThru);
        await Scenario(snapshot, "assign matching: zip block", async (db, queries, record) =>
        {
            await record("outcome", async () => await queries.AssignMatchingAsync(block, inputs.FreeTechnician, UserId));
            await record("rows", () => RangeRows(db, inputs.BlockFrom, inputs.BlockThru));
            await record("holder rows", () => EmployeeRows(db, inputs.Holder));
        });
        await Scenario(snapshot, "assign matching: zip block to its holder", async (db, queries, record) =>
        {
            await record("outcome", async () => await queries.AssignMatchingAsync(block, inputs.Holder, UserId));
            await record("rows", () => RangeRows(db, inputs.BlockFrom, inputs.BlockThru));
        });
        await Scenario(snapshot, "assign matching: small states", async (db, queries, record) =>
        {
            await record("outcome", async () => await queries.AssignMatchingAsync(
                new("US", ZipAssignmentOption.State, inputs.SmallStates, [], [], [], null, null), inputs.FreeTechnician, UserId));
            await record("rows", () => EmployeeRows(db, inputs.FreeTechnician));
        });
        await Scenario(snapshot, "assign matching: area code", async (db, queries, record) =>
        {
            await record("outcome", async () => await queries.AssignMatchingAsync(
                new("US", ZipAssignmentOption.AreaCode, [inputs.HolderRows[0].State], [inputs.HolderAreaCode], [], [], null, null), inputs.FreeTechnician, UserId));
            await record("technician rows", () => Count(db, inputs.FreeTechnician));
            await record("holder rows", () => EmployeeRows(db, inputs.Holder));
        });
        await Scenario(snapshot, "assign matching: county", async (db, queries, record) =>
        {
            await record("outcome", async () => await queries.AssignMatchingAsync(
                new("US", ZipAssignmentOption.County, [inputs.HolderRows[0].State], [], [inputs.HolderCounty], [], null, null), inputs.FreeTechnician, UserId));
            await record("technician rows", () => EmployeeRows(db, inputs.FreeTechnician));
            await record("holder rows", () => EmployeeRows(db, inputs.Holder));
        });
        await Scenario(snapshot, "assign matching: city", async (db, queries, record) =>
        {
            await record("outcome", async () => await queries.AssignMatchingAsync(
                new("US", ZipAssignmentOption.City, [inputs.HolderRows[0].State], [], [], [inputs.HolderCity], null, null), inputs.FreeTechnician, UserId));
            await record("technician rows", () => EmployeeRows(db, inputs.FreeTechnician));
            await record("holder rows", () => Rows(db, holderZips));
        });
        await Scenario(snapshot, "assign matching: nothing matches", async (db, queries, record) =>
        {
            await record("outcome", async () => await queries.AssignMatchingAsync(
                new("US", ZipAssignmentOption.State, ["ZZ"], [], [], [], null, null), inputs.FreeTechnician, UserId));
        });
        await Scenario(snapshot, "assign matching: Canada province", async (db, queries, record) =>
        {
            await record("outcome", async () => await queries.AssignMatchingAsync(
                new("CA", ZipAssignmentOption.State, [inputs.Province], [], [], [], null, null), inputs.FreeTechnician, UserId));
            await record("rows", () => EmployeeRows(db, inputs.FreeTechnician));
        });
        await Scenario(snapshot, "assign matching: Canada city", async (db, queries, record) =>
        {
            await record("outcome", async () => await queries.AssignMatchingAsync(
                new("CA", ZipAssignmentOption.City, [inputs.Province], [], [], [inputs.ProvinceCity], null, null), inputs.FreeTechnician, UserId));
            await record("rows", () => EmployeeRows(db, inputs.FreeTechnician));
        });
        await Scenario(snapshot, "assign matching: Canada county", async (db, queries, record) =>
        {
            await record("outcome", async () => await queries.AssignMatchingAsync(
                new("CA", ZipAssignmentOption.County, [inputs.Province], [], ["X"], [], null, null), inputs.FreeTechnician, UserId));
        });
        await Scenario(snapshot, "assign matching: unknown employee", async (db, queries, record) =>
        {
            await record("outcome", async () => await queries.AssignMatchingAsync(block, inputs.UnknownEmployee, UserId));
            await record("rows", () => RangeRows(db, inputs.BlockFrom, inputs.BlockThru));
        });
    }

    private static async Task ReassignAsync(ResultSnapshot snapshot, Inputs inputs)
    {
        await Scenario(snapshot, "reassign: employee without zip codes", async (db, queries, record) =>
        {
            await record("outcome", async () => await queries.ReassignAsync(inputs.FreeTechnician, inputs.Holder, new byte[8], UserId));
        });
        await Scenario(snapshot, "reassign: stale row version", async (db, queries, record) =>
        {
            await record("outcome", async () => await queries.ReassignAsync(inputs.Holder, inputs.FreeTechnician, new byte[8], UserId));
            await record("rows", () => EmployeeRows(db, inputs.Holder));
        });
        await Scenario(snapshot, "reassign: all to a technician without zip codes", async (db, queries, record) =>
        {
            var version = await RowVersion(db, inputs.Holder, last: true);
            await record("outcome", async () => await queries.ReassignAsync(inputs.Holder, inputs.FreeTechnician, version, UserId));
            await record("holder rows", () => EmployeeRows(db, inputs.Holder));
            await record("technician rows", () => EmployeeRows(db, inputs.FreeTechnician));
        });
        await Scenario(snapshot, "reassign: overlapping zip codes", async (db, queries, record) =>
        {
            var unassigned = inputs.Unassigned[0];
            await record("setup", async () => await queries.AddUnassignedAsync("US", [unassigned with { EmployeeId = inputs.Holder }, unassigned with { EmployeeId = inputs.SecondHolder }], UserId));
            var version = await RowVersion(db, inputs.SecondHolder, last: false);
            await record("outcome", async () => await queries.ReassignAsync(inputs.SecondHolder, inputs.Holder, version, UserId));
            await record("second holder rows", () => EmployeeRows(db, inputs.SecondHolder));
            await record("holder rows", () => EmployeeRows(db, inputs.Holder));
        });
        await Scenario(snapshot, "reassign: to itself", async (db, queries, record) =>
        {
            var version = await RowVersion(db, inputs.SecondHolder, last: false);
            await record("outcome", async () => await queries.ReassignAsync(inputs.SecondHolder, inputs.SecondHolder, version, UserId));
            await record("rows", () => EmployeeRows(db, inputs.SecondHolder));
        });
        await Scenario(snapshot, "reassign: unknown new employee", async (db, queries, record) =>
        {
            var version = await RowVersion(db, inputs.SecondHolder, last: false);
            await record("outcome", async () => await queries.ReassignAsync(inputs.SecondHolder, inputs.UnknownEmployee, version, UserId));
            await record("rows", () => EmployeeRows(db, inputs.SecondHolder));
        });
    }

    private static async Task EraseAsync(ResultSnapshot snapshot, Inputs inputs)
    {
        var state = inputs.HolderRows[0].State;
        var cases = new List<(string Name, int EmployeeId, string Country, ZipCodeCriteria? Criteria)>
        {
            ("all US", inputs.Holder, "US", null),
            ("all CA", inputs.Holder, "CA", null),
            ("all US of an employee without zip codes", inputs.FreeTechnician, "US", null),
            ("state", inputs.Holder, "US", new("US", ZipAssignmentOption.State, [state], [], [], [], null, null)),
            ("states lower case", inputs.Holder, "US", new("US", ZipAssignmentOption.State, [.. inputs.HolderStates.Select(s => s.ToLowerInvariant())], [], [], [], null, null)),
            ("no states", inputs.Holder, "US", new("US", ZipAssignmentOption.State, [], [], [], [], null, null)),
            ("area code", inputs.Holder, "US", new("US", ZipAssignmentOption.AreaCode, [.. inputs.HolderStates], [inputs.HolderAreaCode], [], [], null, null)),
            ("area code in another state", inputs.Holder, "US", new("US", ZipAssignmentOption.AreaCode, ["ZZ"], [inputs.HolderAreaCode], [], [], null, null)),
            ("county", inputs.Holder, "US", new("US", ZipAssignmentOption.County, [.. inputs.HolderStates], [], [inputs.HolderCounty, inputs.MismatchCounty], [], null, null)),
            ("city", inputs.Holder, "US", new("US", ZipAssignmentOption.City, [.. inputs.HolderStates], [], [], [inputs.HolderCity, inputs.MismatchCity], null, null)),
            ("zip block", inputs.Holder, "US", new("US", ZipAssignmentOption.ZipCodeBlock, [], [], [], [], inputs.BlockFrom, inputs.BlockThru)),
            ("zip block reversed", inputs.Holder, "US", new("US", ZipAssignmentOption.ZipCodeBlock, [], [], [], [], inputs.BlockThru, inputs.BlockFrom)),
            ("zip block as Canada", inputs.Holder, "CA", new("US", ZipAssignmentOption.ZipCodeBlock, [], [], [], [], inputs.BlockFrom, inputs.BlockThru)),
            ("Canada province", inputs.Holder, "CA", new("CA", ZipAssignmentOption.State, [state], [], [], [], null, null)),
            ("unknown option", inputs.Holder, "US", new("US", "notAnOption", [state], [], [], [], null, null)),
        };
        foreach (var (name, employeeId, country, criteria) in cases)
        {
            await Scenario(snapshot, $"erase: {name}", async (db, queries, record) =>
            {
                await record("outcome", async () => await queries.EraseAsync(employeeId, country, criteria));
                await record("rows", () => EmployeeRows(db, employeeId));
                await record("neighbour rows", () => EmployeeRows(db, inputs.SecondHolder));
            });
        }

        await Scenario(snapshot, "erase: Canada zip codes", async (db, queries, record) =>
        {
            var rows = inputs.CanadaZips.Select(r => r with { EmployeeId = inputs.Holder }).ToList();
            await record("setup", async () => await queries.AddUnassignedAsync("CA", rows, UserId));
            await record("outcome city", async () => await queries.EraseAsync(
                inputs.Holder, "CA", new("CA", ZipAssignmentOption.City, [inputs.Province], [], [], [inputs.CanadaZipCity], null, null)));
            await record("rows after city", () => EmployeeRows(db, inputs.Holder));
            await record("outcome all", async () => await queries.EraseAsync(inputs.Holder, "CA", null));
            await record("rows", () => EmployeeRows(db, inputs.Holder));
        });
    }

    private static async Task AddUnassignedAsync(ResultSnapshot snapshot, Inputs inputs)
    {
        var unassigned = inputs.Unassigned;
        await Scenario(snapshot, "add unassigned: unknown zip", async (db, queries, record) =>
        {
            await record("outcome", async () => await queries.AddUnassignedAsync("US", [unassigned[0] with { EmployeeId = inputs.FreeTechnician }, new("00000", "TX", "48113", inputs.FreeTechnician)], UserId));
            await record("rows", () => Rows(db, [unassigned[0].Zip]));
        });
        await Scenario(snapshot, "add unassigned: zip a technician has", async (db, queries, record) =>
        {
            await record("outcome", async () => await queries.AddUnassignedAsync("US", [unassigned[0] with { EmployeeId = inputs.FreeTechnician }, inputs.HolderRows[0] with { EmployeeId = inputs.FreeTechnician }], UserId));
            await record("rows", () => Rows(db, [unassigned[0].Zip]));
        });
        await Scenario(snapshot, "add unassigned: zip a technician has, without employee", async (db, queries, record) =>
        {
            await record("outcome", async () => await queries.AddUnassignedAsync("US", [inputs.HolderRows[0] with { EmployeeId = null }], UserId));
        });
        await Scenario(snapshot, "add unassigned: several", async (db, queries, record) =>
        {
            var rows = new List<ZipCodeRow>
            {
                unassigned[0] with { EmployeeId = inputs.FreeTechnician },
                unassigned[0] with { EmployeeId = inputs.FreeTechnician },
                unassigned[1] with { EmployeeId = inputs.Holder },
                unassigned[1] with { EmployeeId = inputs.FreeTechnician },
                unassigned[2] with { EmployeeId = null },
                inputs.NonTechnicianRow with { EmployeeId = inputs.FreeTechnician },
                inputs.NonTechnicianRow,
            };
            rows.AddRange(inputs.MultipleRowZip.Select(r => r with { EmployeeId = inputs.SecondHolder }).Reverse());
            await record("outcome", async () => await queries.AddUnassignedAsync("US", rows, UserId));
            await record("rows", () => Rows(db, [.. rows.Select(r => r.Zip).Distinct()]));
        });
        await Scenario(snapshot, "add unassigned: nothing", async (db, queries, record) =>
        {
            await record("outcome", async () => await queries.AddUnassignedAsync("US", [], UserId));
        });
        await Scenario(snapshot, "add unassigned: only rows without employee", async (db, queries, record) =>
        {
            await record("outcome", async () => await queries.AddUnassignedAsync("US", [unassigned[0], unassigned[1]], UserId));
            await record("rows", () => Rows(db, [unassigned[0].Zip, unassigned[1].Zip]));
        });
        await Scenario(snapshot, "add unassigned: Canada", async (db, queries, record) =>
        {
            var rows = inputs.CanadaZips.Select(r => r with { EmployeeId = inputs.FreeTechnician }).ToList();
            await record("outcome", async () => await queries.AddUnassignedAsync("CA", rows, UserId));
            await record("rows", () => Rows(db, [.. rows.Select(r => r.Zip)]));
        });
        await Scenario(snapshot, "add unassigned: US zip as Canada", async (db, queries, record) =>
        {
            await record("outcome", async () => await queries.AddUnassignedAsync("CA", [unassigned[0] with { EmployeeId = inputs.FreeTechnician }], UserId));
        });
        await Scenario(snapshot, "add unassigned: unknown employee", async (db, queries, record) =>
        {
            await record("outcome", async () => await queries.AddUnassignedAsync("US", [unassigned[0] with { EmployeeId = inputs.UnknownEmployee }], UserId));
            await record("rows", () => Rows(db, [unassigned[0].Zip]));
        });
    }

    // ---- Helpers ----

    private delegate Task Record(string step, Func<Task<object?>> action);

    /// <summary>One scenario in its own transaction (rolled back): every step is recorded as "scenario: step".</summary>
    private static async Task Scenario(ResultSnapshot snapshot, string name, Func<LocalDatabase, ZipCodeAssignmentQueries, Record, Task> body)
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new ZipCodeAssignmentQueries(db.Context);
        await body(db, queries, (step, action) => snapshot.AddOutcomeAsync($"{name}: {step}", action));
    }

    private static async Task<object?> Rows(LocalDatabase db, string[] zips) =>
        await db.ReadRowsAsync($"SELECT {RowColumns} FROM [dbo].[emp_zip] WHERE [zip] IN @zips ORDER BY [zip], [emp_id];", new { zips });

    private static async Task<object?> RangeRows(LocalDatabase db, string from, string thru) =>
        await db.ReadRowsAsync($"SELECT {RowColumns} FROM [dbo].[emp_zip] WHERE [zip] >= @from AND [zip] <= @thru ORDER BY [zip], [emp_id];", new { from, thru });

    private static async Task<object?> EmployeeRows(LocalDatabase db, int employeeId) =>
        await db.ReadRowsAsync($"SELECT {RowColumns} FROM [dbo].[emp_zip] WHERE [emp_id] = @employeeId ORDER BY [zip];", new { employeeId });

    private static async Task<object?> Count(LocalDatabase db, int employeeId) =>
        (await db.QueryAsync<int>("SELECT COUNT(*) FROM [dbo].[emp_zip] WHERE [emp_id] = @employeeId;", new { employeeId })).Single();

    private static async Task<byte[]> RowVersion(LocalDatabase db, int employeeId, bool last) =>
        (await db.QueryAsync<byte[]>(
            $"SELECT TOP (1) [curr_timestamp] FROM [dbo].[emp_zip] WHERE [emp_id] = @employeeId ORDER BY [zip]{(last ? " DESC" : string.Empty)};",
            new { employeeId })).Single();

    /// <summary>The keys of the scenarios, read from the data by plain lookups.</summary>
    private sealed record Inputs(
        int Holder,
        int SecondHolder,
        int FreeTechnician,
        int UnknownEmployee,
        IReadOnlyList<ZipCodeRow> HolderRows,
        IReadOnlyList<string> HolderStates,
        string HolderAreaCode,
        string HolderCounty,
        string MismatchCounty,
        string HolderCity,
        string MismatchCity,
        string BlockFrom,
        string BlockThru,
        ZipCodeRow NonTechnicianRow,
        IReadOnlyList<ZipCodeRow> Unassigned,
        IReadOnlyList<ZipCodeRow> MultipleRowZip,
        IReadOnlyList<string> SmallStates,
        string Province,
        string ProvinceCity,
        IReadOnlyList<ZipCodeRow> CanadaZips,
        string CanadaZipCity)
    {
        public static async Task<Inputs> ReadAsync(LocalDatabase db)
        {
            var holders = await db.QueryAsync<int>(
                $"SELECT TOP (2) ez.[emp_id] FROM [dbo].[emp_zip] ez INNER JOIN [dbo].[employee] e ON e.[emp_id] = ez.[emp_id] WHERE {ActiveTechnician} " +
                "GROUP BY ez.[emp_id] HAVING COUNT(*) BETWEEN 2 AND 40 ORDER BY COUNT(*) DESC, ez.[emp_id];");
            var free = (await db.QueryAsync<int>(
                $"SELECT TOP (1) e.[emp_id] FROM [dbo].[employee] e WHERE {ActiveTechnician} " +
                "AND NOT EXISTS (SELECT 1 FROM [dbo].[emp_zip] z WHERE z.[emp_id] = e.[emp_id]) ORDER BY e.[emp_id];")).Single();
            var unknown = (await db.QueryAsync<int>("SELECT MAX([emp_id]) + 1000 FROM [dbo].[employee];")).Single();
            var holderRows = await db.QueryAsync<ZipCodeRow>(
                "SELECT RTRIM([zip]) AS Zip, RTRIM([state]) AS State, RTRIM([fips]) AS Fips, [emp_id] AS EmployeeId FROM [dbo].[emp_zip] WHERE [emp_id] = @holder ORDER BY [zip];",
                new { holder = holders[0] });
            var holderStates = holderRows.Select(r => r.State).Distinct().Order(StringComparer.Ordinal).ToList();

            // Area code, county and city of the first zip code of the holder, and the county and city of a zip code whose
            // emp_zip fips or state differs from zipcode_us (if any), so the Erase portions show which table they read.
            var first = holderRows[0];
            var areaCode = (await db.QueryAsync<string>(
                "SELECT TOP (1) RTRIM([area_cd]) FROM [dbo].[zipcode_us] WHERE [zip] = @Zip AND [state] = @State ORDER BY [area_cd];", first)).Single();
            var county = (await db.QueryAsync<string>(
                "SELECT RTRIM([county]) FROM [dbo].[fips] WHERE [fips] = @Fips;", first)).Single();
            var city = (await db.QueryAsync<string>(
                "SELECT TOP (1) RTRIM([city]) FROM [dbo].[zipcode_us] WHERE [zip] = @Zip ORDER BY [city];", first)).Single();
            var mismatch = (await db.QueryAsync<(string County, string City)>(
                "SELECT TOP (1) RTRIM(f.[county]), RTRIM(zu.[city]) FROM [dbo].[emp_zip] ez INNER JOIN [dbo].[zipcode_us] zu ON zu.[zip] = ez.[zip] " +
                "INNER JOIN [dbo].[fips] f ON f.[fips] = zu.[fips] WHERE ez.[emp_id] = @holder ORDER BY CASE WHEN zu.[fips] <> ez.[fips] THEN 0 ELSE 1 END, ez.[zip] DESC, zu.[city];",
                new { holder = holders[0] })).Single();

            var nonTechnician = (await db.QueryAsync<ZipCodeRow>(
                "SELECT TOP (1) RTRIM(ez.[zip]) AS Zip, RTRIM(ez.[state]) AS State, RTRIM(ez.[fips]) AS Fips, ez.[emp_id] AS EmployeeId FROM [dbo].[emp_zip] ez " +
                "WHERE NOT EXISTS (SELECT 1 FROM [dbo].[emp_zip] o INNER JOIN [dbo].[emp_emp_type] t ON t.[emp_id] = o.[emp_id] AND t.[emp_type_cd] = 'TECH' WHERE o.[zip] = ez.[zip]) " +
                "AND EXISTS (SELECT 1 FROM [dbo].[zipcode_us] zu WHERE zu.[zip] = ez.[zip] AND zu.[state] = ez.[state] AND zu.[fips] = ez.[fips]) ORDER BY ez.[zip], ez.[emp_id];")).Single();
            var unassigned = await db.QueryAsync<ZipCodeRow>(
                "SELECT TOP (3) RTRIM(zu.[zip]) AS Zip, RTRIM(zu.[state]) AS State, RTRIM(zu.[fips]) AS Fips, CAST(NULL AS int) AS EmployeeId FROM [dbo].[zipcode_us] zu " +
                "WHERE NOT EXISTS (SELECT 1 FROM [dbo].[emp_zip] z WHERE z.[zip] = zu.[zip]) " +
                "AND (SELECT COUNT(*) FROM [dbo].[zipcode_us] o WHERE o.[zip] = zu.[zip]) = 1 ORDER BY zu.[zip];");
            var multiple = await db.QueryAsync<ZipCodeRow>(
                "SELECT DISTINCT RTRIM(zu.[zip]) AS Zip, RTRIM(zu.[state]) AS State, RTRIM(zu.[fips]) AS Fips, CAST(NULL AS int) AS EmployeeId FROM [dbo].[zipcode_us] zu " +
                "WHERE zu.[zip] = (SELECT TOP (1) u.[zip] FROM [dbo].[zipcode_us] u WHERE NOT EXISTS (SELECT 1 FROM [dbo].[emp_zip] z WHERE z.[zip] = u.[zip]) " +
                "GROUP BY u.[zip] HAVING COUNT(DISTINCT u.[fips]) > 1 ORDER BY u.[zip]) ORDER BY 1, 2, 3;");
            var smallStates = await db.QueryAsync<string>(
                "SELECT TOP (2) RTRIM([state]) FROM [dbo].[zipcode_us] GROUP BY [state] ORDER BY COUNT(*), [state];");
            var province = (await db.QueryAsync<string>(
                "SELECT TOP (1) RTRIM([state]) FROM [dbo].[zipcode_canada] GROUP BY [state] ORDER BY COUNT(*), [state];")).Single();
            var provinceCity = (await db.QueryAsync<string>(
                "SELECT TOP (1) RTRIM([city]) FROM [dbo].[zipcode_canada] WHERE [state] = @province GROUP BY [city] ORDER BY COUNT(*) DESC, [city];", new { province })).Single();
            var canada = await db.QueryAsync<ZipCodeRow>(
                "SELECT TOP (3) RTRIM(zc.[zip]) AS Zip, RTRIM(zc.[state]) AS State, CAST(NULL AS varchar(5)) AS Fips, CAST(NULL AS int) AS EmployeeId " +
                "FROM [dbo].[zipcode_canada] zc WHERE zc.[state] = @province GROUP BY zc.[zip], zc.[state] ORDER BY zc.[zip];", new { province });
            var canadaCity = (await db.QueryAsync<string>(
                "SELECT TOP (1) RTRIM([city]) FROM [dbo].[zipcode_canada] WHERE [zip] = @Zip ORDER BY [city];", canada[0])).Single();
            var absent = await db.QueryAsync<int>("SELECT COUNT(*) FROM [dbo].[zipcode_us] WHERE [zip] = '00000';");

            Assert.Equal(2, holders.Count);
            Assert.Equal(3, unassigned.Count);
            Assert.True(multiple.Count > 1);
            Assert.Equal(3, canada.Count);
            Assert.Equal(0, absent.Single());

            return new Inputs(
                holders[0], holders[1], free, unknown, holderRows, holderStates, areaCode, county, mismatch.County, city, mismatch.City,
                first.Zip[..3] + "00", first.Zip[..3] + "99", nonTechnician, unassigned, multiple, smallStates, province, provinceCity, canada, canadaCity);
        }
    }
}
