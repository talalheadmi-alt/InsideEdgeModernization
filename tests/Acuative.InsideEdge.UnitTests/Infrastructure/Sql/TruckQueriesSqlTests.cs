using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Inventory.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// Every command of the Trucks screen (lists, lookups, history, maintenance and the legacy procedures), for each filter,
/// sort and value shape, checked against Baselines/TruckQueries.sql.txt.
/// </summary>
public sealed class TruckQueriesSqlTests
{
    /// <summary>The sort keys TruckQueries knows, and one it does not (the default order).</summary>
    private static readonly string[] SortKeys =
    [
        "truckId", "assignedTruckNumber", "vin", "year", "make", "model", "licensePlateNumber", "mileage",
        "activeIndicator", "gpsEnabled", "assignedEmployeeName", "lastUpdateDate", "notAColumn",
    ];

    private static readonly byte[] Version = [0, 0, 0, 0, 0, 1, 2, 3];

    private static readonly DateTime Now = new(2026, 3, 4, 9, 30, 15, 123);

    private static readonly TruckValues Truck = new(
        12, "1FTFW1ET5DFC10312", "K-12", 2019, "FORD", "F-150", 3, "ABC1234", "REG-77", new DateTime(2027, 5, 31), 45210,
        "GOOD", "WEX-0001", "Y", "Y", true, "Spare key in the office");

    private static readonly TruckValues SparseTruck = new(
        null, "VIN-ONLY", null, null, null, null, null, null, null, null, 0, null, null, "N", "N", false, null);

    private static readonly TruckMaintenanceValues Maintenance = new(
        new DateTime(2026, 3, 4), 45300, "JIFFY LUBE", 89.95m, "PO-1", "Oil change", 15, 16);

    private static readonly TruckMaintenanceValues SparseMaintenance = new(
        new DateTime(2026, 3, 5), null, null, 0m, null, null, null, null);

    [Fact]
    public async Task Trucks_sql_matches_its_baseline()
    {
        var baseline = new SqlBaseline("TruckQueries");

        await baseline.RunAsync("list: defaults", (d, c) => Queries(d, c).GetPageAsync(Search()), 0);
        await baseline.RunAsync("list: active only, page 3 of 25", (d, c) => Queries(d, c).GetPageAsync(new TruckSearch(3, 25, null, false, true)), 0);
        await baseline.RunAsync("list: employee id", (d, c) => Queries(d, c).GetPageAsync(Search() with { EmployeeId = 15 }), 0);
        await baseline.RunAsync("list: employee last name with LIKE characters", (d, c) => Queries(d, c).GetPageAsync(Search() with { EmployeeLastNamePrefix = "O'Br_%[x\\" }), 0);
        await baseline.RunAsync("list: truck number beyond smallint", (d, c) => Queries(d, c).GetPageAsync(Search() with { TruckNumber = 40000 }), 0);
        await baseline.RunAsync("list: VIN prefix", (d, c) => Queries(d, c).GetPageAsync(Search() with { VinPrefix = "1FT%" }), 0);
        await baseline.RunAsync(
            "list: every filter",
            (d, c) => Queries(d, c).GetPageAsync(new TruckSearch(2, 10, "make", true, true) { EmployeeId = 15, EmployeeLastNamePrefix = "SMI", TruckNumber = 12, VinPrefix = "1FT" }), 0);
        foreach (var key in SortKeys)
        {
            await baseline.RunAsync($"list: sorted by {key} descending", (d, c) => Queries(d, c).GetPageAsync(new TruckSearch(1, 50, key, true, false)), 0);
        }

        await baseline.RunAsync("list: sorted by assignedEmployeeName ascending", (d, c) => Queries(d, c).GetPageAsync(new TruckSearch(1, 50, "assignedEmployeeName", false, false)), 0);
        await baseline.RunAsync("truck", (d, c) => Queries(d, c).FindAsync(7));
        await baseline.RunAsync("truck number exists", (d, c) => Queries(d, c).TruckNumberExistsAsync(12), false);
        await baseline.RunAsync("truck number exists beyond smallint", (d, c) => Queries(d, c).TruckNumberExistsAsync(40000), false);
        await baseline.RunAsync("employees: all, take raised to 1", (d, c) => Queries(d, c).SearchEmployeesAsync(null, 0));
        await baseline.RunAsync("employees: prefix with LIKE characters, take cut to 200", (d, c) => Queries(d, c).SearchEmployeesAsync("O'Br_%[x", 500));
        await baseline.RunAsync("employees: prefix", (d, c) => Queries(d, c).SearchEmployeesAsync("SMI", 20));
        await baseline.RunAsync("employee", (d, c) => Queries(d, c).FindEmployeeAsync(15));
        await baseline.RunAsync("history", (d, c) => Queries(d, c).GetHistoryAsync(7));
        await baseline.RunAsync("maintenance list", (d, c) => Queries(d, c).GetMaintenanceAsync(7));
        await baseline.RunAsync("maintenance record", (d, c) => Queries(d, c).FindMaintenanceAsync(7, new DateTime(2026, 1, 2, 10, 11, 12, 345)));
        await baseline.RunAsync("save: new truck", (d, c) => Queries(d, c).SaveTruckAsync(Truck, 0, null, 99));
        await baseline.RunAsync("save: existing truck with empty values", (d, c) => Queries(d, c).SaveTruckAsync(SparseTruck, 7, Version, 99));
        await baseline.RunAsync("assign: to an employee", (d, c) => Queries(d, c).AssignEmployeeAsync(7, 15, null, 99));
        await baseline.RunAsync("assign: unassign", (d, c) => Queries(d, c).AssignEmployeeAsync(7, null, 15, 99));
        await baseline.RunAsync("maintenance insert", (d, c) => Queries(d, c).InsertMaintenanceAsync(7, Maintenance, 99), Now, null, SqlBaseline.Rows(new { RowVersion = Version }));
        await baseline.RunAsync("maintenance insert: empty values", (d, c) => Queries(d, c).InsertMaintenanceAsync(7, SparseMaintenance, 99), Now, null, SqlBaseline.Rows(new { RowVersion = Version }));
        await baseline.RunAsync("maintenance update", (d, c) => Queries(d, c).UpdateMaintenanceAsync(7, new DateTime(2026, 3, 1, 8, 0, 0), Maintenance, Version, 99), Now, null, 1);
        await baseline.RunAsync("maintenance update: same day", (d, c) => Queries(d, c).UpdateMaintenanceAsync(7, new DateTime(2026, 3, 4, 8, 0, 0), Maintenance, Version, 99), Now, 1);
        await baseline.RunAsync("maintenance delete", (d, c) => Queries(d, c).DeleteMaintenanceAsync(7, new DateTime(2026, 3, 1, 8, 0, 0), Version), 1);

        baseline.Verify();
    }

    private static TruckQueries Queries(Acuative.InsideEdge.Application.Interfaces.Persistence.IDapperContext dapper, Acuative.InsideEdge.Infrastructure.Persistence.AppDbContext context) => new(dapper, context);

    private static TruckSearch Search() => new(1, 50, null, false, false);
}
