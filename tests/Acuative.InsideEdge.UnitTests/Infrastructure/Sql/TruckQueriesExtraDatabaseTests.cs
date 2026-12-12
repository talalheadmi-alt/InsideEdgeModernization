using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Inventory.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// The reads of the Trucks screen that <see cref="TruckQueriesDatabaseTests"/> does not cover (unknown keys, filters with
/// sorts, paging edges, LIKE characters, number overflow, row limits), compared with the rows recorded from the code
/// before a change. Inputs come from plain lookups. Reads only, inside a transaction that is rolled back.
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class TruckQueriesExtraDatabaseTests
{
    private static readonly string[] SortKeys =
    [
        "truckId", "assignedTruckNumber", "vin", "year", "make", "model", "licensePlateNumber", "mileage",
        "activeIndicator", "gpsEnabled", "assignedEmployeeName", "lastUpdateDate",
    ];

    [LocalDatabaseFact]
    public async Task Truck_reads_return_the_recorded_rows_for_the_remaining_branches()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new TruckQueries(db.Dapper, db.Context);
        var snapshot = new ResultSnapshot("TruckQueriesExtra");

        var unknownTruck = (await db.QueryAsync<int>("SELECT ISNULL(MAX([truck_id]), 0) + 1000 FROM [dbo].[trucks];")).Single();
        var unknownEmployee = (await db.QueryAsync<int>("SELECT ISNULL(MAX([emp_id]), 0) + 1000 FROM [dbo].[employee];")).Single();
        var trucksWithoutHistory = await db.QueryAsync<int>(
            "SELECT TOP (3) t.[truck_id] FROM [dbo].[trucks] t WHERE NOT EXISTS (SELECT 1 FROM [dbo].[truck_chg] c WHERE c.[truck_id] = t.[truck_id]) " +
            "AND NOT EXISTS (SELECT 1 FROM [dbo].[truck_maint] m WHERE m.[truck_id] = t.[truck_id]) ORDER BY t.[truck_id] DESC;");
        var lastTrucks = await db.QueryAsync<int>("SELECT TOP (10) [truck_id] FROM [dbo].[trucks] ORDER BY [truck_id] DESC;");
        var assignedEmployees = await db.QueryAsync<int>(
            "SELECT TOP (5) [emp_id] FROM [dbo].[employee] WHERE [truck_id] IS NOT NULL ORDER BY [emp_id] DESC;");
        var inactiveAssigned = await db.QueryAsync<(int Id, string LastName)>(
            "SELECT TOP (3) [emp_id], LEFT(RTRIM([emp_last_name]), 3) FROM [dbo].[employee] WHERE [truck_id] IS NOT NULL AND [active_ind] <> 'Y' ORDER BY [emp_id];");
        var lastNamePrefixes = await db.QueryAsync<string>(
            "SELECT DISTINCT TOP (5) LEFT(RTRIM([emp_last_name]), 1) FROM [dbo].[employee] WHERE [truck_id] IS NOT NULL AND [active_ind] = 'Y' " +
            "ORDER BY LEFT(RTRIM([emp_last_name]), 1);");
        var fullLastName = (await db.QueryAsync<string>(
            "SELECT TOP (1) RTRIM([emp_last_name]) FROM [dbo].[employee] WHERE [truck_id] IS NOT NULL AND [active_ind] = 'Y' ORDER BY [emp_id] DESC;")).Single();
        var numbers = await db.QueryAsync<int>(
            "SELECT TOP (5) CAST([assigned_truck_num] AS int) FROM [dbo].[trucks] WHERE [assigned_truck_num] IS NOT NULL ORDER BY [assigned_truck_num] DESC, [truck_id];");
        var unusedNumber = (await db.QueryAsync<int>(
            "SELECT TOP (1) n FROM (VALUES (999), (1999), (2999), (30001)) v(n) WHERE NOT EXISTS (SELECT 1 FROM [dbo].[trucks] WHERE [assigned_truck_num] = v.n) ORDER BY n;")).Single();
        var vins = await db.QueryAsync<string>(
            "SELECT TOP (3) RTRIM([vin]) FROM [dbo].[trucks] WHERE [vin] IS NOT NULL AND LEN([vin]) > 5 ORDER BY [truck_id] DESC;");
        var maintenanceKeys = await db.QueryAsync<(int TruckId, DateTime Date)>(
            "SELECT TOP (5) [truck_id], [maint_dt] FROM [dbo].[truck_maint] ORDER BY [maint_dt], [truck_id];");
        var maintenanceWithInactiveDriver = await db.QueryAsync<int>(
            "SELECT DISTINCT TOP (3) m.[truck_id] FROM [dbo].[truck_maint] m JOIN [dbo].[employee] e ON e.[emp_id] = m.[emp_id] " +
            "WHERE e.[active_ind] <> 'Y' ORDER BY m.[truck_id];");
        var maintenanceWithoutPeople = await db.QueryAsync<int>(
            "SELECT DISTINCT TOP (3) [truck_id] FROM [dbo].[truck_maint] WHERE [emp_id] IS NULL OR [approved_by] IS NULL ORDER BY [truck_id];");
        var inactiveEmployees = await db.QueryAsync<int>(
            "SELECT TOP (5) [emp_id] FROM [dbo].[employee] WHERE [active_ind] <> 'Y' ORDER BY [emp_id] DESC;");
        var employeeIdPrefix = (await db.QueryAsync<string>(
            "SELECT TOP (1) LEFT(CONVERT(varchar(11), [emp_id]), 2) FROM [dbo].[employee] WHERE [active_ind] = 'Y' ORDER BY [emp_id] DESC;")).Single();
        var firstNamePrefix = (await db.QueryAsync<string>(
            "SELECT TOP (1) LEFT(RTRIM([emp_first_name]), 3) FROM [dbo].[employee] WHERE [active_ind] = 'Y' AND [emp_first_name] IS NOT NULL ORDER BY [emp_id] DESC;")).Single();
        var total = (await db.QueryAsync<int>("SELECT COUNT(*) FROM [dbo].[trucks];")).Single();

        // ---- list: paging ----
        snapshot.Add("list: page size 1", await queries.GetPageAsync(new TruckSearch(1, 1, null, false, false)));
        snapshot.Add("list: page 3 of 7", await queries.GetPageAsync(new TruckSearch(3, 7, null, false, false)));
        snapshot.Add("list: last page", await queries.GetPageAsync(new TruckSearch((total + 24) / 25, 25, null, false, false)));
        snapshot.Add("list: page past the end", await queries.GetPageAsync(new TruckSearch((total / 25) + 3, 25, null, false, false)));
        snapshot.Add("list: page size 500", await queries.GetPageAsync(new TruckSearch(1, 500, "truckId", true, false)));
        snapshot.Add("list: active only page 2", await queries.GetPageAsync(new TruckSearch(2, 20, null, false, true)));

        // ---- list: sorts with the Active filter, on a later page, key case ----
        foreach (var key in SortKeys)
        {
            snapshot.Add($"list: active by {key} page 2", await queries.GetPageAsync(new TruckSearch(2, 30, key, false, true)));
            snapshot.Add($"list: active by {key} descending page 2", await queries.GetPageAsync(new TruckSearch(2, 30, key, true, true)));
        }

        snapshot.Add("list: sort key upper case", await queries.GetPageAsync(new TruckSearch(1, 20, "VIN", true, false)));
        snapshot.Add("list: empty sort key descending", await queries.GetPageAsync(new TruckSearch(1, 20, string.Empty, true, false)));
        snapshot.Add("list: unknown sort key descending", await queries.GetPageAsync(new TruckSearch(1, 20, "emp_id", true, false)));

        // ---- list: employee id ----
        foreach (var employeeId in assignedEmployees)
        {
            snapshot.Add($"list: employee {employeeId}", await queries.GetPageAsync(Search() with { EmployeeId = employeeId }));
        }

        foreach (var (employeeId, _) in inactiveAssigned)
        {
            snapshot.Add($"list: inactive employee {employeeId}", await queries.GetPageAsync(Search() with { EmployeeId = employeeId }));
            snapshot.Add($"list: inactive employee {employeeId} active only", await queries.GetPageAsync(Search() with { EmployeeId = employeeId, ActiveOnly = true }));
        }

        snapshot.Add("list: unknown employee", await queries.GetPageAsync(Search() with { EmployeeId = unknownEmployee }));
        snapshot.Add("list: employee 0", await queries.GetPageAsync(Search() with { EmployeeId = 0 }));

        // ---- list: employee last name ----
        foreach (var prefix in lastNamePrefixes)
        {
            snapshot.Add($"list: last name '{prefix}'", await queries.GetPageAsync(Search() with { EmployeeLastNamePrefix = prefix }));
            snapshot.Add($"list: last name '{prefix.ToLowerInvariant()}' by name descending",
                await queries.GetPageAsync(Search() with { EmployeeLastNamePrefix = prefix.ToLowerInvariant(), SortBy = "assignedEmployeeName", Descending = true }));
        }

        foreach (var (inactiveId, lastName) in inactiveAssigned)
        {
            snapshot.Add($"list: inactive employee {inactiveId} last name '{lastName}'", await queries.GetPageAsync(Search() with { EmployeeLastNamePrefix = lastName }));
        }

        snapshot.Add("list: full last name", await queries.GetPageAsync(Search() with { EmployeeLastNamePrefix = fullLastName }));
        snapshot.Add("list: full last name with trailing space", await queries.GetPageAsync(Search() with { EmployeeLastNamePrefix = fullLastName + " " }));
        snapshot.Add("list: empty last name", await queries.GetPageAsync(Search() with { EmployeeLastNamePrefix = string.Empty }));
        foreach (var text in new[] { "%", "_", "[", "[a-z]", "\\", "'", "zzzzzz" })
        {
            snapshot.Add($"list: last name '{text}'", await queries.GetPageAsync(Search() with { EmployeeLastNamePrefix = text }));
        }

        // ---- list: truck number (the number is cast to smallint without overflow check) ----
        foreach (var number in numbers.Concat([unusedNumber, 0, -1, 32768, 65536 + numbers[0]]).Distinct())
        {
            snapshot.Add($"list: truck number {number}", await queries.GetPageAsync(Search() with { TruckNumber = number }));
        }

        snapshot.Add("list: truck number active only", await queries.GetPageAsync(Search() with { TruckNumber = numbers[0], ActiveOnly = true }));

        // ---- list: VIN ----
        foreach (var vin in vins)
        {
            snapshot.Add($"list: full VIN {vin}", await queries.GetPageAsync(Search() with { VinPrefix = vin }));
            snapshot.Add($"list: VIN of {vin} first character by year descending", await queries.GetPageAsync(Search() with { VinPrefix = vin[..1], SortBy = "year", Descending = true }));
            snapshot.Add($"list: VIN of {vin} first two characters lower case", await queries.GetPageAsync(Search() with { VinPrefix = vin[..2].ToLowerInvariant() }));
        }

        snapshot.Add("list: empty VIN", await queries.GetPageAsync(Search() with { VinPrefix = string.Empty }));
        foreach (var text in new[] { "%", "_", "[", "\\", "ZZZZZZZZZZ", " " })
        {
            snapshot.Add($"list: VIN '{text}'", await queries.GetPageAsync(Search() with { VinPrefix = text }));
        }

        // ---- one truck, history, maintenance ----
        foreach (var truckId in lastTrucks.Concat(trucksWithoutHistory).Concat(maintenanceWithInactiveDriver).Concat(maintenanceWithoutPeople).Distinct())
        {
            snapshot.Add($"truck {truckId}", await queries.FindAsync(truckId));
            snapshot.Add($"history {truckId}", await queries.GetHistoryAsync(truckId));
            snapshot.Add($"maintenance {truckId}", await queries.GetMaintenanceAsync(truckId));
        }

        foreach (var truckId in new[] { unknownTruck, 0, -1 })
        {
            snapshot.Add($"unknown truck {truckId}", await queries.FindAsync(truckId));
            snapshot.Add($"unknown history {truckId}", await queries.GetHistoryAsync(truckId));
            snapshot.Add($"unknown maintenance {truckId}", await queries.GetMaintenanceAsync(truckId));
        }

        foreach (var (truckId, date) in maintenanceKeys)
        {
            snapshot.Add($"maintenance record {truckId} {date:O}", await queries.FindMaintenanceAsync(truckId, date));
            snapshot.Add($"maintenance record {truckId} {date:O} plus 1 ms", await queries.FindMaintenanceAsync(truckId, date.AddMilliseconds(1)));
            snapshot.Add($"maintenance record {truckId} {date:O} next day", await queries.FindMaintenanceAsync(truckId, date.AddDays(1)));
            snapshot.Add($"maintenance record {truckId} {date:O} on unknown truck", await queries.FindMaintenanceAsync(unknownTruck, date));
        }

        // ---- truck number exists ----
        foreach (var number in numbers.Concat([unusedNumber, -1, 32768, 65536 + numbers[0], -65536 + numbers[1]]).Distinct())
        {
            snapshot.Add($"truck number {number} exists", await queries.TruckNumberExistsAsync(number));
        }

        // ---- employee dropdown ----
        foreach (var (prefix, take) in new (string?, int)[]
        {
            (null, 0), (null, -5), (null, 1), (null, 201), (string.Empty, 30), ("a", 20), ("A ", 20), (employeeIdPrefix, 30),
            (firstNamePrefix, 30), ("_", 20), ("[", 20), ("\\", 20), ("'", 20), ("zzzzzz", 20),
        })
        {
            snapshot.Add($"employees '{prefix}' take {take}", await queries.SearchEmployeesAsync(prefix, take));
        }

        foreach (var employeeId in inactiveEmployees.Concat(assignedEmployees).Concat([unknownEmployee, 0, -1]).Distinct())
        {
            snapshot.Add($"employee {employeeId}", await queries.FindEmployeeAsync(employeeId));
        }

        snapshot.Verify();
    }

    private static TruckSearch Search() => new(1, 50, null, false, false);
}
