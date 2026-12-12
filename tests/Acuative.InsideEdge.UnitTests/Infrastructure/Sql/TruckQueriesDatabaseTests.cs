using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Inventory.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// Every read of the Trucks screen against a local copy of the legacy database, compared with the rows the same reads
/// returned before a change (see <see cref="ResultSnapshot"/>). Inputs are picked from the data by plain lookups that do
/// not use the code under test. Reads only, inside a transaction that is rolled back.
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class TruckQueriesDatabaseTests
{
    private static readonly string[] SortKeys =
    [
        "truckId", "assignedTruckNumber", "vin", "year", "make", "model", "licensePlateNumber", "mileage",
        "activeIndicator", "gpsEnabled", "assignedEmployeeName", "lastUpdateDate", "notAColumn",
    ];

    [LocalDatabaseFact]
    public async Task Trucks_reads_return_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new TruckQueries(db.Dapper, db.Context);
        var snapshot = new ResultSnapshot("TruckQueries");

        var trucks = await db.QueryAsync<int>(
            "SELECT [truck_id] FROM (SELECT TOP (15) [truck_id] FROM [dbo].[trucks] ORDER BY [truck_id]) f " +
            "UNION SELECT [truck_id] FROM (SELECT TOP (10) [truck_id] FROM [dbo].[truck_maint] GROUP BY [truck_id] ORDER BY COUNT(*) DESC, [truck_id]) m " +
            "UNION SELECT [truck_id] FROM (SELECT TOP (10) [truck_id] FROM [dbo].[truck_chg] GROUP BY [truck_id] ORDER BY COUNT(*) DESC, [truck_id]) c " +
            "ORDER BY [truck_id];");
        var employees = await db.QueryAsync<int>(
            "SELECT [emp_id] FROM (SELECT TOP (15) [emp_id] FROM [dbo].[employee] WHERE [truck_id] IS NOT NULL ORDER BY [emp_id]) a " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (10) [emp_id] FROM [dbo].[employee] WHERE [truck_id] IS NULL ORDER BY [emp_id]) n " +
            "ORDER BY [emp_id];");
        var numbers = await db.QueryAsync<int>(
            "SELECT TOP (10) CAST([assigned_truck_num] AS int) FROM [dbo].[trucks] WHERE [assigned_truck_num] IS NOT NULL ORDER BY [truck_id];");
        var maintenanceKeys = await db.QueryAsync<(int TruckId, DateTime Date)>(
            "SELECT TOP (15) [truck_id], [maint_dt] FROM [dbo].[truck_maint] ORDER BY [maint_dt] DESC, [truck_id];");
        var assignedEmployee = (await db.QueryAsync<int>(
            "SELECT TOP (1) [emp_id] FROM [dbo].[employee] WHERE [truck_id] IS NOT NULL ORDER BY [emp_id];")).Single();
        var lastNamePrefix = (await db.QueryAsync<string>(
            "SELECT TOP (1) LEFT(RTRIM([emp_last_name]), 2) FROM [dbo].[employee] WHERE [truck_id] IS NOT NULL AND [active_ind] = 'Y' ORDER BY [emp_id];")).Single();
        var vinPrefix = (await db.QueryAsync<string>(
            "SELECT TOP (1) LEFT(RTRIM([vin]), 3) FROM [dbo].[trucks] WHERE [vin] IS NOT NULL ORDER BY [truck_id];")).Single();
        Assert.NotEmpty(trucks);
        Assert.NotEmpty(employees);

        snapshot.Add("list: defaults", await queries.GetPageAsync(Search()));
        snapshot.Add("list: active only", await queries.GetPageAsync(Search() with { ActiveOnly = true }));
        snapshot.Add("list: page 2 of 10", await queries.GetPageAsync(new TruckSearch(2, 10, null, false, false)));
        foreach (var key in SortKeys)
        {
            snapshot.Add($"list: by {key}", await queries.GetPageAsync(new TruckSearch(1, 50, key, false, false)));
            snapshot.Add($"list: by {key} descending", await queries.GetPageAsync(new TruckSearch(1, 50, key, true, false)));
        }

        snapshot.Add("list: employee id", await queries.GetPageAsync(Search() with { EmployeeId = assignedEmployee }));
        snapshot.Add("list: employee id without a truck", await queries.GetPageAsync(Search() with { EmployeeId = employees[^1] }));
        snapshot.Add("list: employee last name", await queries.GetPageAsync(Search() with { EmployeeLastNamePrefix = lastNamePrefix }));
        snapshot.Add("list: employee last name with LIKE characters", await queries.GetPageAsync(Search() with { EmployeeLastNamePrefix = "%_[" }));
        snapshot.Add("list: truck number", await queries.GetPageAsync(Search() with { TruckNumber = numbers[0] }));
        snapshot.Add("list: VIN", await queries.GetPageAsync(Search() with { VinPrefix = vinPrefix }));
        snapshot.Add("list: VIN and active only", await queries.GetPageAsync(Search() with { VinPrefix = vinPrefix, ActiveOnly = true }));

        foreach (var truckId in trucks)
        {
            snapshot.Add($"truck {truckId}", await queries.FindAsync(truckId));
            snapshot.Add($"history {truckId}", await queries.GetHistoryAsync(truckId));
            snapshot.Add($"maintenance {truckId}", await queries.GetMaintenanceAsync(truckId));
        }

        foreach (var number in numbers.Concat([0, 32767, 40000]))
        {
            snapshot.Add($"truck number {number} exists", await queries.TruckNumberExistsAsync(number));
        }

        foreach (var (prefix, take) in new (string?, int)[] { (null, 200), (null, 1000), ("A", 20), ("S", 50), ("MC", 20), ("O'", 20), ("1", 20), ("%", 20) })
        {
            snapshot.Add($"employees '{prefix}' take {take}", await queries.SearchEmployeesAsync(prefix, take));
        }

        foreach (var employeeId in employees)
        {
            snapshot.Add($"employee {employeeId}", await queries.FindEmployeeAsync(employeeId));
        }

        foreach (var (truckId, date) in maintenanceKeys)
        {
            snapshot.Add($"maintenance record {truckId} {date:O}", await queries.FindMaintenanceAsync(truckId, date));
        }

        snapshot.Verify();
    }

    private static TruckSearch Search() => new(1, 50, null, false, false);
}
