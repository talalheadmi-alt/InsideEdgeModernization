using Acuative.InsideEdge.Application.Setup.Geography.Contracts;
using Acuative.InsideEdge.Application.Setup.Geography.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Geography.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// Every read of the Zip Code Assignment screen against a local copy of the legacy database, compared with the rows the
/// same reads returned before a change (see <see cref="ResultSnapshot"/>). Inputs come from plain lookups. Reads only,
/// inside a transaction that is rolled back.
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class ZipCodeAssignmentQueriesDatabaseTests
{
    private const string ActiveTechnician =
        "e.[active_ind] = 'Y' AND e.[emp_last_name] <> '' AND EXISTS (SELECT 1 FROM [dbo].[emp_emp_type] t WHERE t.[emp_id] = e.[emp_id] AND t.[emp_type_cd] = 'TECH')";

    private static readonly string[] SortKeys =
    [
        ZipCodeSort.Zip, ZipCodeSort.Zone, ZipCodeSort.Fips, ZipCodeSort.County, ZipCodeSort.City, ZipCodeSort.State,
        ZipCodeSort.AreaCode, ZipCodeSort.EmployeeId, ZipCodeSort.EmployeeName, "notAColumn",
    ];

    private static readonly string[] Operators =
    [
        UnassignedZipOperator.Equal, UnassignedZipOperator.GreaterThan, UnassignedZipOperator.LessThan,
        UnassignedZipOperator.GreaterOrEqual, UnassignedZipOperator.LessOrEqual, UnassignedZipOperator.NotEqual,
    ];

    [LocalDatabaseFact]
    public async Task Zip_code_assignment_reads_return_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new ZipCodeAssignmentQueries(db.Context);
        var snapshot = new ResultSnapshot("ZipCodeAssignmentQueries");

        // ---- Inputs ----
        var technicians = await db.QueryAsync<int>(
            $"SELECT TOP (6) e.[emp_id] FROM [dbo].[employee] e WHERE {ActiveTechnician} ORDER BY e.[emp_id];");
        var holders = await db.QueryAsync<int>(
            "SELECT [emp_id] FROM (SELECT TOP (3) ez.[emp_id] FROM [dbo].[emp_zip] ez GROUP BY ez.[emp_id] HAVING COUNT(*) BETWEEN 5 AND 40 ORDER BY ez.[emp_id]) a " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (1) ez.[emp_id] FROM [dbo].[emp_zip] ez GROUP BY ez.[emp_id] ORDER BY COUNT(*) DESC, ez.[emp_id]) b " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (1) ez.[emp_id] FROM [dbo].[emp_zip] ez WHERE NOT EXISTS (SELECT 1 FROM [dbo].[emp_emp_type] t " +
            "WHERE t.[emp_id] = ez.[emp_id] AND t.[emp_type_cd] = 'TECH') ORDER BY ez.[emp_id]) c ORDER BY 1;");
        var inactive = (await db.QueryAsync<int>(
            "SELECT TOP (1) e.[emp_id] FROM [dbo].[employee] e WHERE e.[active_ind] <> 'Y' AND EXISTS (SELECT 1 FROM [dbo].[emp_emp_type] t " +
            "WHERE t.[emp_id] = e.[emp_id] AND t.[emp_type_cd] = 'TECH') ORDER BY e.[emp_id];")).Single();
        var unknownEmployee = (await db.QueryAsync<int>("SELECT MAX([emp_id]) + 1000 FROM [dbo].[employee];")).Single();
        var usStates = await db.QueryAsync<string>(
            "SELECT [state] FROM (SELECT TOP (2) RTRIM([state]) AS [state] FROM [dbo].[zipcode_us] GROUP BY [state] ORDER BY COUNT(*), [state]) s " +
            "UNION SELECT 'NC' UNION SELECT 'MO' ORDER BY 1;");
        var provinces = await db.QueryAsync<string>(
            "SELECT TOP (3) RTRIM([state]) FROM [dbo].[zipcode_canada] GROUP BY [state] ORDER BY COUNT(*), [state];");
        var ncAreaCodes = await db.QueryAsync<string>(
            "SELECT TOP (2) RTRIM([area_cd]) FROM [dbo].[zipcode_us] WHERE [state] = 'NC' GROUP BY [area_cd] ORDER BY COUNT(*), [area_cd];");
        var ncCounties = await db.QueryAsync<string>(
            "SELECT TOP (2) RTRIM(f.[county]) FROM [dbo].[zipcode_us] zu INNER JOIN [dbo].[fips] f ON f.[fips] = zu.[fips] WHERE zu.[state] = 'NC' " +
            "GROUP BY f.[county] ORDER BY COUNT(*), f.[county];");
        var ncCities = await db.QueryAsync<string>(
            "SELECT TOP (2) RTRIM([city]) FROM [dbo].[zipcode_us] WHERE [state] = 'NC' GROUP BY [city] ORDER BY COUNT(*) DESC, [city];");
        var nuAreaCodes = await db.QueryAsync<string>(
            "SELECT TOP (2) RTRIM([area_cd]) FROM [dbo].[zipcode_canada] WHERE [state] = 'NU' AND [area_cd] IS NOT NULL GROUP BY [area_cd] ORDER BY [area_cd];");
        var nuCities = await db.QueryAsync<string>(
            "SELECT TOP (2) RTRIM([city]) FROM [dbo].[zipcode_canada] WHERE [state] = 'NU' GROUP BY [city] ORDER BY COUNT(*) DESC, [city];");
        Assert.NotEmpty(technicians);
        Assert.NotEmpty(holders);
        Assert.NotEmpty(ncAreaCodes);
        Assert.NotEmpty(nuCities);

        // ---- Technicians ----
        foreach (var prefix in new string?[] { null, "", "1", "10", "101", "1011", "9", "%", "1_", "[1]", "x" })
        {
            snapshot.Add($"technicians prefix {(prefix is null ? "null" : $"'{prefix}'")}", await queries.GetTechniciansAsync(prefix, null));
        }

        snapshot.Add("technicians: no ids", await queries.GetTechniciansAsync(null, []));
        snapshot.Add("technicians: ids", await queries.GetTechniciansAsync(null, [.. technicians, .. holders, inactive, unknownEmployee]));
        snapshot.Add("technicians: ids and prefix", await queries.GetTechniciansAsync("10", [.. technicians, .. holders]));
        snapshot.Add("technicians: unknown id", await queries.GetTechniciansAsync(null, [unknownEmployee]));

        // ---- Lists ----
        foreach (var state in usStates.Concat(["nc", "ZZ", ""]))
        {
            snapshot.Add($"area codes US {state}", await queries.GetAreaCodesAsync("US", state));
            snapshot.Add($"counties {state}", await queries.GetCountiesAsync(state));
            snapshot.Add($"cities US {state}", await queries.GetCitiesAsync("US", state));
        }

        foreach (var province in provinces.Concat(["ON", "nu", "ZZ"]))
        {
            snapshot.Add($"area codes CA {province}", await queries.GetAreaCodesAsync("CA", province));
            snapshot.Add($"cities CA {province}", await queries.GetCitiesAsync("CA", province));
        }

        snapshot.Add("area codes other country", await queries.GetAreaCodesAsync("XX", "NU"));
        snapshot.Add("cities other country", await queries.GetCitiesAsync("XX", "NU"));

        // ---- Assigned ----
        foreach (var employeeId in holders.Concat([technicians[0], unknownEmployee]))
        {
            snapshot.Add($"assigned US {employeeId}", await queries.GetAssignedAsync(employeeId, "US", ZipCodeSort.Zip, false, 1, 50));
            snapshot.Add($"assigned CA {employeeId}", await queries.GetAssignedAsync(employeeId, "CA", ZipCodeSort.Zip, false, 1, 50));
        }

        var sample = holders[0];
        var largest = (await db.QueryAsync<int>("SELECT TOP (1) [emp_id] FROM [dbo].[emp_zip] GROUP BY [emp_id] ORDER BY COUNT(*) DESC, [emp_id];")).Single();
        foreach (var key in SortKeys)
        {
            snapshot.Add($"assigned US {sample} by {key}", await queries.GetAssignedAsync(sample, "US", key, false, 1, 50));
            snapshot.Add($"assigned US {sample} by {key} descending", await queries.GetAssignedAsync(sample, "US", key, true, 1, 50));
            snapshot.Add($"assigned US largest by {key} page 3", await queries.GetAssignedAsync(largest, "US", key, false, 3, 20));
            snapshot.Add($"assigned US largest by {key} descending page 3", await queries.GetAssignedAsync(largest, "US", key, true, 3, 20));
            snapshot.Add($"assigned CA {sample} by {key} descending", await queries.GetAssignedAsync(sample, "CA", key, true, 1, 50));
        }

        snapshot.Add("assigned US largest page 2 of 10", await queries.GetAssignedAsync(largest, "US", ZipCodeSort.Zip, false, 2, 10));
        snapshot.Add("assigned US largest last page", await queries.GetAssignedAsync(largest, "US", ZipCodeSort.Zip, false, 13, 100));
        snapshot.Add("assigned US largest past the end", await queries.GetAssignedAsync(largest, "US", ZipCodeSort.Zip, false, 500, 100));
        snapshot.Add("assigned US largest page size 1", await queries.GetAssignedAsync(largest, "US", ZipCodeSort.Zip, true, 1, 1));
        snapshot.Add("assigned US largest page size 2000", await queries.GetAssignedAsync(largest, "US", ZipCodeSort.State, false, 1, 2000));
        snapshot.Add("assigned other country", await queries.GetAssignedAsync(sample, "XX", ZipCodeSort.Zip, false, 1, 50));

        // ---- Candidates ----
        var candidates = new List<(string Name, ZipCodeCriteria Criteria)>
        {
            ("US state small", Criteria("US", ZipAssignmentOption.State, states: usStates.Where(s => s is not ("NC" or "MO")).ToArray())),
            ("US state NC", Criteria("US", ZipAssignmentOption.State, states: ["NC"])),
            ("US state NC MO", Criteria("US", ZipAssignmentOption.State, states: ["NC", "MO"])),
            ("US state lower case", Criteria("US", ZipAssignmentOption.State, states: ["nc"])),
            ("US state none", Criteria("US", ZipAssignmentOption.State, states: [])),
            ("US state unknown", Criteria("US", ZipAssignmentOption.State, states: ["ZZ"])),
            ("US area code", Criteria("US", ZipAssignmentOption.AreaCode, states: ["NC"], areaCodes: ncAreaCodes)),
            ("US area code other state", Criteria("US", ZipAssignmentOption.AreaCode, states: ["MO"], areaCodes: ncAreaCodes)),
            ("US area code none", Criteria("US", ZipAssignmentOption.AreaCode, states: ["NC"], areaCodes: [])),
            ("US county", Criteria("US", ZipAssignmentOption.County, states: ["NC"], counties: ncCounties)),
            ("US county GATES and BATES", Criteria("US", ZipAssignmentOption.County, states: ["NC", "MO"], counties: ["GATES", "BATES"])),
            ("US county unknown", Criteria("US", ZipAssignmentOption.County, states: ["NC"], counties: ["NOT A COUNTY"])),
            ("US city", Criteria("US", ZipAssignmentOption.City, states: ["NC"], cities: ncCities)),
            ("US city quote", Criteria("US", ZipAssignmentOption.City, states: ["NC"], cities: ["O'NEAL", "%"])),
            ("US zip block", Criteria("US", ZipAssignmentOption.ZipCodeBlock, zipFrom: "27900", zipThru: "27999")),
            ("US zip block one zip", Criteria("US", ZipAssignmentOption.ZipCodeBlock, zipFrom: "64780", zipThru: "64780")),
            ("US zip block reversed", Criteria("US", ZipAssignmentOption.ZipCodeBlock, zipFrom: "27999", zipThru: "27900")),
            ("US zip block open from", Criteria("US", ZipAssignmentOption.ZipCodeBlock, zipFrom: null, zipThru: "00999")),
            ("US zip block prefix", Criteria("US", ZipAssignmentOption.ZipCodeBlock, zipFrom: "2793", zipThru: "2794")),
            ("CA province", Criteria("CA", ZipAssignmentOption.State, states: provinces.Take(1).ToArray())),
            ("CA province NU", Criteria("CA", ZipAssignmentOption.State, states: ["NU"])),
            ("CA area code", Criteria("CA", ZipAssignmentOption.AreaCode, states: ["NU"], areaCodes: nuAreaCodes)),
            ("CA city", Criteria("CA", ZipAssignmentOption.City, states: ["NU"], cities: nuCities)),
            ("CA zip block", Criteria("CA", ZipAssignmentOption.ZipCodeBlock, zipFrom: "X0A0A0", zipThru: "X0A0Z9")),
            ("CA county", Criteria("CA", ZipAssignmentOption.County, states: ["NU"], counties: ["NU"])),
            ("US unknown option", Criteria("US", "notAnOption", states: ["NC"])),
        };
        foreach (var (name, criteria) in candidates)
        {
            await AddOrThrownAsync(snapshot, $"candidates {name}", () => queries.GetCandidatesAsync(criteria, ZipCodeSort.Zip, false, 1, 50));
        }

        var nc = Criteria("US", ZipAssignmentOption.State, states: ["NC"]);
        var nu = Criteria("CA", ZipAssignmentOption.State, states: ["NU"]);
        var block = Criteria("US", ZipAssignmentOption.ZipCodeBlock, zipFrom: "27900", zipThru: "27999");
        foreach (var key in SortKeys)
        {
            snapshot.Add($"candidates NC by {key}", await queries.GetCandidatesAsync(nc, key, false, 2, 25));
            snapshot.Add($"candidates NC by {key} descending", await queries.GetCandidatesAsync(nc, key, true, 2, 25));
            snapshot.Add($"candidates block by {key}", await queries.GetCandidatesAsync(block, key, false, 1, 100));
            snapshot.Add($"candidates block by {key} descending", await queries.GetCandidatesAsync(block, key, true, 1, 100));
            snapshot.Add($"candidates NU by {key}", await queries.GetCandidatesAsync(nu, key, false, 1, 30));
            snapshot.Add($"candidates NU by {key} descending", await queries.GetCandidatesAsync(nu, key, true, 1, 30));
        }

        snapshot.Add("candidates NC past the end", await queries.GetCandidatesAsync(nc, ZipCodeSort.Zip, false, 1000, 50));
        snapshot.Add("candidates NC page size 1", await queries.GetCandidatesAsync(nc, ZipCodeSort.Zip, false, 7, 1));
        snapshot.Add("candidates NU last page", await queries.GetCandidatesAsync(nu, ZipCodeSort.Zip, false, 2, 30));

        // ---- Unassigned ----
        snapshot.Add("unassigned US all", await queries.GetUnassignedAsync(new("US", null, null, null), 1, 50));
        snapshot.Add("unassigned US page 40", await queries.GetUnassignedAsync(new("US", null, null, null), 40, 25));
        snapshot.Add("unassigned US past the end", await queries.GetUnassignedAsync(new("US", null, null, null), 100000, 50));
        snapshot.Add("unassigned US column without operator", await queries.GetUnassignedAsync(new("US", UnassignedZipColumn.Zip, null, "27937"), 1, 20));
        snapshot.Add("unassigned US column without value", await queries.GetUnassignedAsync(new("US", UnassignedZipColumn.Zip, UnassignedZipOperator.Equal, null), 1, 20));
        snapshot.Add("unassigned CA all", await queries.GetUnassignedAsync(new("CA", null, null, null), 1, 50));
        snapshot.Add("unassigned CA page 1000", await queries.GetUnassignedAsync(new("CA", null, null, null), 1000, 25));
        snapshot.Add("unassigned other country", await queries.GetUnassignedAsync(new("XX", null, null, null), 1, 20));

        var usFilters = new (string Column, string Value)[]
        {
            (UnassignedZipColumn.Zip, "27937"), (UnassignedZipColumn.Zip, "06269"), (UnassignedZipColumn.Zone, "5"),
            (UnassignedZipColumn.Fips, "37073"), (UnassignedZipColumn.State, "MH"), (UnassignedZipColumn.AreaCode, "252"),
        };
        foreach (var (column, value) in usFilters)
        {
            foreach (var comparison in Operators)
            {
                snapshot.Add($"unassigned US {column} {comparison} {value}", await queries.GetUnassignedAsync(new("US", column, comparison, value), 1, 20));
            }
        }

        foreach (var comparison in Operators)
        {
            snapshot.Add($"unassigned CA zip {comparison}", await queries.GetUnassignedAsync(new("CA", UnassignedZipColumn.Zip, comparison, "X0A0A5"), 1, 20));
        }

        snapshot.Add("unassigned CA province", await queries.GetUnassignedAsync(new("CA", UnassignedZipColumn.State, UnassignedZipOperator.Equal, "NU"), 1, 100));
        snapshot.Add("unassigned CA city", await queries.GetUnassignedAsync(new("CA", UnassignedZipColumn.City, UnassignedZipOperator.Equal, nuCities[0]), 1, 100));
        snapshot.Add("unassigned CA area code", await queries.GetUnassignedAsync(new("CA", UnassignedZipColumn.AreaCode, UnassignedZipOperator.Equal, "867"), 1, 20));
        snapshot.Add("unassigned US zip with spaces", await queries.GetUnassignedAsync(new("US", UnassignedZipColumn.Zip, UnassignedZipOperator.Equal, "00905  "), 1, 20));
        snapshot.Add("unassigned US zip quote", await queries.GetUnassignedAsync(new("US", UnassignedZipColumn.Zip, UnassignedZipOperator.Equal, "O'1"), 1, 20));
        await AddOrThrownAsync(snapshot, "unassigned US zone not a number", () => queries.GetUnassignedAsync(new("US", UnassignedZipColumn.Zone, UnassignedZipOperator.Equal, "x"), 1, 20));
        await AddOrThrownAsync(snapshot, "unassigned US zone negative", () => queries.GetUnassignedAsync(new("US", UnassignedZipColumn.Zone, UnassignedZipOperator.Equal, "-1"), 1, 20));
        await AddOrThrownAsync(snapshot, "unassigned US city column", () => queries.GetUnassignedAsync(new("US", UnassignedZipColumn.City, UnassignedZipOperator.Equal, "GATES"), 1, 20));
        await AddOrThrownAsync(snapshot, "unassigned CA zone column", () => queries.GetUnassignedAsync(new("CA", UnassignedZipColumn.Zone, UnassignedZipOperator.Equal, "5"), 1, 20));
        await AddOrThrownAsync(snapshot, "unassigned US unknown operator", () => queries.GetUnassignedAsync(new("US", UnassignedZipColumn.Zip, "like", "27937"), 1, 20));

        snapshot.Verify();
    }

    private static ZipCodeCriteria Criteria(
        string country, string option, string[]? states = null, IReadOnlyList<string>? areaCodes = null, IReadOnlyList<string>? counties = null,
        IReadOnlyList<string>? cities = null, string? zipFrom = null, string? zipThru = null) =>
        new(country, option, states ?? [], areaCodes ?? [], counties ?? [], cities ?? [], zipFrom, zipThru);

    /// <summary>The result, or the exception type a read throws before it reaches the database (a guard is behaviour too).</summary>
    private static async Task AddOrThrownAsync<T>(ResultSnapshot snapshot, string scenario, Func<Task<T>> read)
    {
        try
        {
            await snapshot.AddAsync(scenario, read);
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException or OverflowException)
        {
            snapshot.Add(scenario, new { Exception = exception.GetType().Name });
        }
    }
}
