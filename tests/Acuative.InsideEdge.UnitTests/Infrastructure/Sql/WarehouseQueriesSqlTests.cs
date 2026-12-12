using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Inventory.Queries;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Inventory.Repositories;
using Acuative.InsideEdge.SharedKernel.Paging;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// Every command of the Warehouse and Warehouse Bin screens (WarehouseQueries and WarehouseReadRepository), checked
/// against Baselines/WarehouseQueries.sql.txt and Baselines/WarehouseReadRepository.sql.txt.
/// </summary>
public sealed class WarehouseQueriesSqlTests
{
    [Fact]
    public async Task Warehouse_sql_matches_its_baseline()
    {
        var baseline = new SqlBaseline("WarehouseQueries");

        await baseline.RunAsync("active country", (d, c) => Queries(d, c).IsActiveCountryAsync("USA"), false);
        await baseline.RunAsync("employee: not found", (d, c) => Queries(d, c).FindEmployeeAsync(15), false);
        await baseline.RunAsync("employee: found", (d, c) => Queries(d, c).FindEmployeeAsync(15), true);
        await baseline.RunAsync("other non-depot warehouse", (d, c) => Queries(d, c).FindOtherNonDepotWarehouseAsync(15, null));
        await baseline.RunAsync("other non-depot warehouse: one excluded", (d, c) => Queries(d, c).FindOtherNonDepotWarehouseAsync(15, 300));
        await baseline.RunAsync("test rooms", (d, c) => Queries(d, c).CountTestRoomsAsync(300, null), 0);
        await baseline.RunAsync("test rooms: one excluded", (d, c) => Queries(d, c).CountTestRoomsAsync(300, 301), 0);
        await baseline.RunAsync("warehouse", (d, c) => Queries(d, c).FindWarehouseAsync(300));
        await baseline.RunAsync("bin exists", (d, c) => Queries(d, c).BinExistsAsync("A", 3, "B"), false);
        await baseline.RunAsync("sub-warehouses", (d, c) => Queries(d, c).GetSubWarehousesAsync(300));
        await baseline.RunAsync("parent warehouses", (d, c) => Queries(d, c).GetParentWarehousesAsync());
        await baseline.RunAsync("employees", (d, c) => Queries(d, c).GetEmployeesAsync());
        await baseline.RunAsync("countries", (d, c) => Queries(d, c).GetCountriesAsync());
        await baseline.RunAsync("states: every country", (d, c) => Queries(d, c).GetStatesAsync(null));
        await baseline.RunAsync("states: one country", (d, c) => Queries(d, c).GetStatesAsync("USA"));
        await baseline.RunAsync("bin racks", (d, c) => Queries(d, c).GetBinRacksAsync());
        await baseline.RunAsync("bin uprights", (d, c) => Queries(d, c).GetBinUprightsAsync());
        await baseline.RunAsync("bin shelves", (d, c) => Queries(d, c).GetBinShelvesAsync());
        await baseline.RunAsync("bin locations: all", (d, c) => Queries(d, c).GetBinLocationsAsync(null, null));
        await baseline.RunAsync("bin locations: rack and upright", (d, c) => Queries(d, c).GetBinLocationsAsync("A", 3));

        baseline.Verify();
    }

    [Fact]
    public async Task Warehouse_reads_match_their_baseline()
    {
        var baseline = new SqlBaseline("WarehouseReadRepository");
        var rows = SqlBaseline.Rows(
            new { WhseId = 300, WhseDesc = "MAIN", EmpId = (int?)15, ParentWhseId = (int?)100, LastUpdateUserId = 99 },
            new { WhseId = 301, WhseDesc = "TEST", EmpId = (int?)null, ParentWhseId = (int?)null, LastUpdateUserId = 98 });
        var one = SqlBaseline.Rows(
            new { WhseId = 300, WhseDesc = "MAIN", EmpId = (int?)15, ParentWhseId = (int?)100, LastUpdateUserId = 99 });
        var noParent = SqlBaseline.Rows(
            new { WhseId = 301, WhseDesc = "TEST", EmpId = (int?)null, ParentWhseId = (int?)null, LastUpdateUserId = 98 });

        await baseline.RunAsync("page: empty", (d, c) => Repository(d, c).GetPageAsync<WarehouseDto>(new PageRequest()));
        await baseline.RunAsync("page: rows with an employee and a parent", (d, c) => Repository(d, c).GetPageAsync<WarehouseDto>(new PageRequest()), 2, rows);
        await baseline.RunAsync("page: rows without a parent", (d, c) => Repository(d, c).GetPageAsync<WarehouseDto>(new PageRequest()), 1, noParent);
        await baseline.RunAsync("key: not found", (d, c) => Repository(d, c).GetByKeyAsync<WarehouseDto>([300]));
        await baseline.RunAsync("key: found", (d, c) => Repository(d, c).GetByKeyAsync<WarehouseDto>([300]), one);

        baseline.Verify();
    }

    private static WarehouseQueries Queries(IDapperContext dapper, AppDbContext context) => new(context);

    private static WarehouseReadRepository Repository(IDapperContext dapper, AppDbContext context) => new(context, dapper);
}
