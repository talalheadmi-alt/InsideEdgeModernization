using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Inventory.Queries;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Inventory.Repositories;
using Acuative.InsideEdge.SharedKernel.Paging;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>Every read of the Warehouse and Warehouse Bin screens against a local copy of the legacy database (see <see cref="ResultSnapshot"/>).</summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class WarehouseQueriesDatabaseTests
{
    [LocalDatabaseFact]
    public async Task Warehouse_reads_return_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new WarehouseQueries(db.Context);
        var repository = new WarehouseReadRepository(db.Context, db.Dapper);
        var snapshot = new ResultSnapshot("WarehouseQueries");

        var owned = await db.QueryAsync<(int EmpId, int WhseId)>(
            "SELECT TOP (8) [emp_id], [whse_id] FROM [dbo].[warehouse] WHERE [emp_id] IS NOT NULL AND [depot_ind] = 'N' ORDER BY [whse_id];");
        var parents = await db.QueryAsync<int>(
            "SELECT [parent_whse_id] FROM (SELECT TOP (6) [parent_whse_id] FROM [dbo].[warehouse] WHERE [parent_whse_id] IS NOT NULL " +
            "GROUP BY [parent_whse_id] ORDER BY SUM(CASE WHEN [testroom_ind] = 'Y' THEN 1 ELSE 0 END) DESC, COUNT(*) DESC, [parent_whse_id]) p ORDER BY 1;");
        var warehouses = await db.QueryAsync<int>(
            "SELECT [whse_id] FROM (SELECT TOP (10) [whse_id] FROM [dbo].[warehouse] ORDER BY [whse_id]) f " +
            "UNION SELECT [whse_id] FROM (SELECT TOP (5) [whse_id] FROM [dbo].[warehouse] WHERE [parent_whse_id] IS NOT NULL ORDER BY [whse_id] DESC) c ORDER BY 1;");
        var bins = await db.QueryAsync<(string Rack, byte Upright, string Shelf)>(
            "SELECT RTRIM([rack]), [upright], RTRIM([shelf]) FROM (SELECT [rack], [upright], [shelf], " +
            "ROW_NUMBER() OVER (ORDER BY [rack], [upright], [shelf]) AS n FROM [dbo].[bin]) b WHERE n % 2500 = 1 ORDER BY 1, 2, 3;");
        var employees = await db.QueryAsync<int>(
            "SELECT [emp_id] FROM (SELECT TOP (5) [emp_id] FROM [dbo].[employee] ORDER BY [emp_id]) f " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (5) [emp_id] FROM [dbo].[emp_emp_type] GROUP BY [emp_id] HAVING COUNT(*) > 1 ORDER BY [emp_id]) m ORDER BY 1;");
        Assert.NotEmpty(owned);
        Assert.NotEmpty(parents);
        Assert.NotEmpty(bins);

        foreach (var country in new[] { "USA", "CAN", "usa", "XX" })
        {
            snapshot.Add($"country {country} active", await queries.IsActiveCountryAsync(country));
            snapshot.Add($"states of {country}", await queries.GetStatesAsync(country));
        }

        foreach (var employeeId in employees.Append(-1))
        {
            snapshot.Add($"employee {employeeId}", await queries.FindEmployeeAsync(employeeId));
        }

        foreach (var (employeeId, warehouseId) in owned)
        {
            snapshot.Add($"other non-depot warehouse of {employeeId}", await queries.FindOtherNonDepotWarehouseAsync(employeeId, null));
            snapshot.Add($"other non-depot warehouse of {employeeId} but {warehouseId}", await queries.FindOtherNonDepotWarehouseAsync(employeeId, warehouseId));
        }

        foreach (var parentId in parents)
        {
            snapshot.Add($"test rooms of {parentId}", await queries.CountTestRoomsAsync(parentId, null));
            snapshot.Add($"test rooms of {parentId} but one", await queries.CountTestRoomsAsync(parentId, warehouses[^1]));
            snapshot.Add($"sub-warehouses of {parentId}", await queries.GetSubWarehousesAsync(parentId));
        }

        foreach (var warehouseId in warehouses.Append(-1))
        {
            snapshot.Add($"warehouse {warehouseId}", await queries.FindWarehouseAsync(warehouseId));
            snapshot.Add($"row {warehouseId}", await repository.GetByKeyAsync<WarehouseDto>([warehouseId]));
        }

        foreach (var (rack, upright, shelf) in bins)
        {
            snapshot.Add($"bin {rack}-{upright}-{shelf} exists", await queries.BinExistsAsync(rack, upright, shelf));
            snapshot.Add($"bin locations {rack}-{upright}", await queries.GetBinLocationsAsync(rack, upright));
            snapshot.Add($"bin locations {rack}", await queries.GetBinLocationsAsync(rack, null));
        }

        // GetStatesAsync(null) and GetBinLocationsAsync(null, ...) throw before reaching the database (a null DbString
        // parameter); the SQL baseline records that.
        snapshot.Add("bin ZZ exists", await queries.BinExistsAsync("ZZ", 99, "ZZ"));
        snapshot.Add("parent warehouses", await queries.GetParentWarehousesAsync());
        snapshot.Add("employees", await queries.GetEmployeesAsync());
        snapshot.Add("countries", await queries.GetCountriesAsync());
        snapshot.Add("bin racks", await queries.GetBinRacksAsync());
        snapshot.Add("bin uprights", await queries.GetBinUprightsAsync());
        snapshot.Add("bin shelves", await queries.GetBinShelvesAsync());
        snapshot.Add("page", (await repository.GetPageAsync<WarehouseDto>(new PageRequest())).Value);
        snapshot.Add("page 3 of 20", (await repository.GetPageAsync<WarehouseDto>(new PageRequest { Page = 3, PageSize = 20 })).Value);
        snapshot.Add("page by description", (await repository.GetPageAsync<WarehouseDto>(new PageRequest { SortBy = "whseDesc", SortDescending = true })).Value);

        snapshot.Verify();
    }
}
