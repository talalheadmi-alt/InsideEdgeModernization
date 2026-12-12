using Acuative.InsideEdge.Application.Setup.Geography.Contracts;
using Acuative.InsideEdge.Application.Setup.Geography.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Geography.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// Every command of the Zip Code Assignment screen (reads, and the deletes and updates of the writes), checked against
/// Baselines/ZipCodeAssignmentQueries.sql.txt. Values travel as parameters, never inside the SQL text. The inserts of
/// the writes go through SaveChanges and are covered by the database tests.
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class ZipCodeAssignmentQueriesSqlTests
{
    private const string Hostile = "TX'); DELETE FROM emp_zip; --";

    private static readonly DateTime Now = new(2026, 1, 2, 3, 4, 5);

    [Fact]
    public async Task Zip_code_assignment_sql_matches_its_baseline()
    {
        var baseline = new SqlBaseline("ZipCodeAssignmentQueries");

        // ---- Lists ----
        await baseline.RunAsync("technicians: no ids", (_, c) => Queries(c).GetTechniciansAsync(null, []));
        await baseline.RunAsync("technicians: all", (_, c) => Queries(c).GetTechniciansAsync(null, null));
        await baseline.RunAsync("technicians: id prefix", (_, c) => Queries(c).GetTechniciansAsync("101", null));
        await baseline.RunAsync("technicians: ids and prefix", (_, c) => Queries(c).GetTechniciansAsync("1", [7, 9]));
        await baseline.RunAsync("area codes: US", (_, c) => Queries(c).GetAreaCodesAsync("US", "NC"));
        await baseline.RunAsync("area codes: Canada", (_, c) => Queries(c).GetAreaCodesAsync("CA", "ON"));
        await baseline.RunAsync("counties", (_, c) => Queries(c).GetCountiesAsync("NC"));
        await baseline.RunAsync("cities: US", (_, c) => Queries(c).GetCitiesAsync("US", "NC"));
        await baseline.RunAsync("cities: Canada", (_, c) => Queries(c).GetCitiesAsync("CA", "ON"));

        // ---- Grids ----
        await baseline.RunAsync("assigned: US by zip descending", (_, c) => Queries(c).GetAssignedAsync(7, "US", ZipCodeSort.Zip, true, 2, 50), 0);
        await baseline.RunAsync("assigned: US by area code", (_, c) => Queries(c).GetAssignedAsync(7, "US", ZipCodeSort.AreaCode, false, 1, 50), 0);
        await baseline.RunAsync("assigned: US by county", (_, c) => Queries(c).GetAssignedAsync(7, "US", ZipCodeSort.County, false, 1, 50), 0);
        await baseline.RunAsync("assigned: Canada by city descending", (_, c) => Queries(c).GetAssignedAsync(7, "CA", ZipCodeSort.City, true, 1, 50), 0);
        await baseline.RunAsync("assigned: Canada by zone", (_, c) => Queries(c).GetAssignedAsync(7, "CA", ZipCodeSort.Zone, false, 1, 50), 0);
        await baseline.RunAsync("candidates: US state by zip", (_, c) => Queries(c).GetCandidatesAsync(Criteria("US", ZipAssignmentOption.State), ZipCodeSort.Zip, false, 1, 50), 0);
        await baseline.RunAsync("candidates: US state by state descending", (_, c) => Queries(c).GetCandidatesAsync(Criteria("US", ZipAssignmentOption.State), ZipCodeSort.State, true, 1, 50), 0);
        await baseline.RunAsync("candidates: US hostile city", (_, c) => Queries(c).GetCandidatesAsync(Criteria("US", ZipAssignmentOption.City, Hostile, Hostile), ZipCodeSort.Zip, false, 2, 50), 0);
        await baseline.RunAsync("candidates: US area code by zone", (_, c) => Queries(c).GetCandidatesAsync(Criteria("US", ZipAssignmentOption.AreaCode), ZipCodeSort.Zone, false, 1, 50), 0);
        await baseline.RunAsync("candidates: US county by employee name", (_, c) => Queries(c).GetCandidatesAsync(Criteria("US", ZipAssignmentOption.County), ZipCodeSort.EmployeeName, true, 1, 50), 0);
        await baseline.RunAsync("candidates: US zip block by employee id", (_, c) => Queries(c).GetCandidatesAsync(Criteria("US", ZipAssignmentOption.ZipCodeBlock), ZipCodeSort.EmployeeId, false, 1, 50), 0);
        await baseline.RunAsync("candidates: Canada city by fips (falls back to zip)", (_, c) => Queries(c).GetCandidatesAsync(Criteria("CA", ZipAssignmentOption.City, "ON", "TORONTO"), ZipCodeSort.Fips, false, 1, 50), 0);
        await baseline.RunAsync("candidates: Canada area code by city", (_, c) => Queries(c).GetCandidatesAsync(Criteria("CA", ZipAssignmentOption.AreaCode, "ON", "416"), ZipCodeSort.City, false, 1, 50), 0);
        await baseline.RunAsync("candidates: Canada county", (_, c) => Queries(c).GetCandidatesAsync(Criteria("CA", ZipAssignmentOption.County, "ON"), ZipCodeSort.Zip, false, 1, 50), 0);
        await baseline.RunAsync("unassigned: US", (_, c) => Queries(c).GetUnassignedAsync(new UnassignedZipCriteria("US", null, null, null), 3, 50), 0);
        await baseline.RunAsync("unassigned: US zone", (_, c) => Queries(c).GetUnassignedAsync(new UnassignedZipCriteria("US", UnassignedZipColumn.Zone, UnassignedZipOperator.GreaterOrEqual, "4"), 1, 50), 0);
        await baseline.RunAsync("unassigned: US hostile state", (_, c) => Queries(c).GetUnassignedAsync(new UnassignedZipCriteria("US", UnassignedZipColumn.State, UnassignedZipOperator.NotEqual, Hostile), 1, 50), 0);
        await baseline.RunAsync("unassigned: US zone above the smallint range", (_, c) => Queries(c).GetUnassignedAsync(new UnassignedZipCriteria("US", UnassignedZipColumn.Zone, UnassignedZipOperator.GreaterOrEqual, "40000"), 1, 50), 0);
        await baseline.RunAsync("unassigned: US zone below a number above the smallint range", (_, c) => Queries(c).GetUnassignedAsync(new UnassignedZipCriteria("US", UnassignedZipColumn.Zone, UnassignedZipOperator.LessThan, "40000"), 1, 50), 0);
        await baseline.RunAsync("unassigned: US zip", (_, c) => Queries(c).GetUnassignedAsync(new UnassignedZipCriteria("US", UnassignedZipColumn.Zip, UnassignedZipOperator.LessThan, "75001"), 1, 50), 0);
        await baseline.RunAsync("unassigned: Canada", (_, c) => Queries(c).GetUnassignedAsync(new UnassignedZipCriteria("CA", null, null, null), 1, 50), 0);
        await baseline.RunAsync("unassigned: Canada city", (_, c) => Queries(c).GetUnassignedAsync(new UnassignedZipCriteria("CA", UnassignedZipColumn.City, UnassignedZipOperator.Equal, "TORONTO"), 1, 50), 0);
        await baseline.RunAsync("unassigned: Canada area code", (_, c) => Queries(c).GetUnassignedAsync(new UnassignedZipCriteria("CA", UnassignedZipColumn.AreaCode, UnassignedZipOperator.NotEqual, "416"), 1, 50), 0);
        await baseline.RunAsync("unassigned: Canada zone", (_, c) => Queries(c).GetUnassignedAsync(new UnassignedZipCriteria("CA", UnassignedZipColumn.Zone, UnassignedZipOperator.Equal, "4"), 1, 50));

        // ---- Writes ----
        var known = SqlBaseline.Rows(new { Zip = "75001", State = "TX ", Fips = "48113" });
        var twoHolders = SqlBaseline.Rows(
            new { Zip = "75001    ", EmployeeId = 9, IsTechnician = true },
            new { Zip = "75001    ", EmployeeId = 10, IsTechnician = true });
        ZipCodeRow[] heldRows = [new("75001", "TX", "48113", 9), new("75001", "TX", "48113", 10)];
        await baseline.RunAsync("assign: unknown zip", (_, c) => Queries(c).AssignAsync("US", 7, [new ZipCodeRow("750<1", "T&X", "48113", 9)], 1));
        await baseline.RunAsync("assign: Canada unknown zip", (_, c) => Queries(c).AssignAsync("CA", 7, [new ZipCodeRow("K1A0B1", "ON", null, null)], 1));
        await baseline.RunAsync("assign: changed", (_, c) => Queries(c).AssignAsync("US", 7, heldRows, 1), known);
        await baseline.RunAsync("assign: move one row, remove the second", (_, c) => Queries(c).AssignAsync("US", 7, heldRows, 1), known, twoHolders, Now, 1, 1);
        await baseline.RunAsync(
            "assign matching: zip block",
            (_, c) => Queries(c).AssignMatchingAsync(Criteria("US", ZipAssignmentOption.ZipCodeBlock), 7, 1),
            SqlBaseline.Rows(new { Zip = "75001", State = "TX ", Fips = "48113", EmployeeId = (int?)9 }),
            SqlBaseline.Rows(new { Zip = "75002    " }),
            Now,
            1);
        await baseline.RunAsync("reassign: nothing assigned", (_, c) => Queries(c).ReassignAsync(7, 9, [0, 0, 0, 0, 0, 0, 7, 209], 1), false);
        await baseline.RunAsync("reassign: changed", (_, c) => Queries(c).ReassignAsync(7, 9, [0, 0, 0, 0, 0, 0, 7, 209], 1), true, false);
        await baseline.RunAsync("reassign", (_, c) => Queries(c).ReassignAsync(7, 9, [0, 0, 0, 0, 0, 0, 7, 209], 1), true, true, 1, 2);
        await baseline.RunAsync("add unassigned: unknown zip", (_, c) => Queries(c).AddUnassignedAsync("US", [new ZipCodeRow("75001", "TX", "48113", 9)], 1));
        await baseline.RunAsync("add unassigned: changed", (_, c) => Queries(c).AddUnassignedAsync("US", [new ZipCodeRow("75001", "TX", "48113", 9)], 1), known, twoHolders);
        await baseline.RunAsync("erase: all US", (_, c) => Queries(c).EraseAsync(7, "US", null), 3);
        await baseline.RunAsync("erase: all Canada", (_, c) => Queries(c).EraseAsync(7, "CA", null), 3);
        await baseline.RunAsync("erase: state", (_, c) => Queries(c).EraseAsync(7, "US", Criteria("US", ZipAssignmentOption.State, Hostile)), 3);
        await baseline.RunAsync("erase: area code", (_, c) => Queries(c).EraseAsync(7, "US", Criteria("US", ZipAssignmentOption.AreaCode)), 3);
        await baseline.RunAsync("erase: Canada area code", (_, c) => Queries(c).EraseAsync(7, "CA", Criteria("CA", ZipAssignmentOption.AreaCode, "ON", "416")), 3);
        await baseline.RunAsync("erase: county", (_, c) => Queries(c).EraseAsync(7, "US", Criteria("US", ZipAssignmentOption.County)), 3);
        await baseline.RunAsync("erase: city", (_, c) => Queries(c).EraseAsync(7, "US", Criteria("US", ZipAssignmentOption.City)), 3);
        await baseline.RunAsync("erase: Canada city", (_, c) => Queries(c).EraseAsync(7, "CA", Criteria("CA", ZipAssignmentOption.City, "ON", "TORONTO")), 3);
        await baseline.RunAsync("erase: zip block", (_, c) => Queries(c).EraseAsync(7, "US", Criteria("US", ZipAssignmentOption.ZipCodeBlock)), 3);
        await baseline.RunAsync("erase: Canada zip block", (_, c) => Queries(c).EraseAsync(7, "CA", Criteria("CA", ZipAssignmentOption.ZipCodeBlock)), 3);
        await baseline.RunAsync("erase: unknown option", (_, c) => Queries(c).EraseAsync(7, "US", Criteria("US", "notAnOption")));

        baseline.Verify();
    }


    /// <summary>
    /// A zone filter above the smallint range (fips.zone) matches as the former int comparison did: no zone is at or above
    /// it and every zone is below it.
    /// </summary>
    [LocalDatabaseFact]
    public async Task A_zone_above_the_smallint_range_compares_like_an_int()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new ZipCodeAssignmentQueries(db.Context);

        var all = await queries.GetUnassignedAsync(new UnassignedZipCriteria("US", null, null, null), 1, 1);
        var atOrAbove = await queries.GetUnassignedAsync(new UnassignedZipCriteria("US", UnassignedZipColumn.Zone, UnassignedZipOperator.GreaterOrEqual, "40000"), 1, 1);
        var below = await queries.GetUnassignedAsync(new UnassignedZipCriteria("US", UnassignedZipColumn.Zone, UnassignedZipOperator.LessThan, "40000"), 1, 1);
        var expected = (await db.QueryAsync<int>(
            "SELECT COUNT(*) FROM (SELECT DISTINCT zu.[zip], zu.[state], zu.[fips], f.[zone], zu.[area_cd] FROM [dbo].[zipcode_us] zu " +
            "INNER JOIN [dbo].[fips] f ON f.[fips] = zu.[fips] WHERE NOT EXISTS (SELECT 1 FROM [dbo].[emp_zip] tz INNER JOIN [dbo].[emp_emp_type] tt " +
            "ON tt.[emp_id] = tz.[emp_id] AND tt.[emp_type_cd] = 'TECH' WHERE tz.[zip] = zu.[zip]) AND f.[zone] < @value) u;",
            new { value = 40000 })).Single();

        Assert.Equal(0, atOrAbove.TotalCount);
        Assert.Equal(all.TotalCount, below.TotalCount);
        Assert.Equal(expected, below.TotalCount);
    }

    private static ZipCodeCriteria Criteria(string country, string option, string state = "TX", string value = "DALLAS") =>
        new(country, option, [state], [value], [value], [value], "75001", "75099");

    private static ZipCodeAssignmentQueries Queries(AppDbContext context) => new(context);
}
