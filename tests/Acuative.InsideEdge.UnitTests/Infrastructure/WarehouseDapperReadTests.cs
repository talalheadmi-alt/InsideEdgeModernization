using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;
using Acuative.InsideEdge.SharedKernel.Paging;

namespace Acuative.InsideEdge.UnitTests.Infrastructure;

/// <summary>
/// Preservation checks for the backend naming cleanup: every Dapper read of the warehouse and warehouse bin screens
/// fills every field of its result type. Sample rows are keyed by legacy column names, so a select alias that does not
/// match a renamed property or constructor parameter shows up here as a default value.
/// </summary>
public sealed class WarehouseDapperReadTests
{
    private static readonly DateTime Updated = new(2024, 5, 6, 7, 8, 9);
    private static readonly byte[] Version = [0, 0, 0, 0, 0, 0, 7, 209];

    private static TableDapperContext Employees() => new TableDapperContext()
        .Add("employee", ("emp_id", 7), ("emp_last_name", "Doe"), ("emp_first_name", "John"), ("emp_type_cd", "TE"), ("active_ind", "Y"))
        .Add("emp_emp_type", ("emp_id", 7), ("emp_type_cd", "TE"));

    [Fact]
    public async Task Warehouse_bin_read_by_key_fills_every_column_and_the_updater_name()
    {
        var dapper = Employees().Add("whse_bin",
            ("whse_id", 1), ("rack", "A"), ("upright", (byte)3), ("shelf", "B"), ("comments", "Top shelf"),
            ("last_update_userid", 7), ("last_update_dt", Updated), ("curr_timestamp", Version), ("active_ind", "Y"));
        using var context = TestModel.CreateContext();

        var row = await new WhseBinReadRepository(context, dapper).GetByKeyAsync<WhseBinDto>([1, "A", (byte)3, "B"]);

        Assert.NotNull(row);
        Assert.Equal(1, row.WhseId);
        Assert.Equal("A", row.Rack);
        Assert.Equal(3, row.Upright);
        Assert.Equal("B", row.Shelf);
        Assert.Equal("Top shelf", row.Comments);
        Assert.Equal(7, row.LastUpdateUserId);
        Assert.Equal(Updated, row.LastUpdateDt);
        Assert.Equal(Version, row.RowVersion);
        Assert.Equal("Y", row.ActiveInd);
        Assert.Equal("7 - Doe, John", row.LastUpdateUserName);
        Assert.Contains("FROM [dbo].[whse_bin] WHERE [whse_id] = @k0 AND [rack] = @k1 AND [upright] = @k2 AND [shelf] = @k3", dapper.Statements[0]);
    }

    [Fact]
    public async Task Warehouse_bin_page_fills_the_rows_and_the_total()
    {
        var dapper = Employees()
            .Add("whse_bin", ("whse_id", 1), ("rack", "A"), ("upright", (byte)3), ("shelf", "B"), ("last_update_userid", 7),
                ("last_update_dt", Updated), ("curr_timestamp", Version), ("active_ind", "Y"))
            .Add("whse_bin", ("whse_id", 1), ("rack", "A"), ("upright", (byte)4), ("shelf", "C"), ("last_update_userid", 8),
                ("last_update_dt", Updated), ("curr_timestamp", Version), ("active_ind", "N"));
        using var context = TestModel.CreateContext();

        var page = await new WhseBinReadRepository(context, dapper).GetPageAsync<WhseBinDto>(new PageRequest());

        Assert.True(page.IsSuccess);
        Assert.Equal(2, page.Value.TotalCount);
        Assert.Equal([(byte)3, (byte)4], page.Value.Items.Select(r => r.Upright));
        Assert.Equal(["7 - Doe, John", "8"], page.Value.Items.Select(r => r.LastUpdateUserName));
        Assert.Equal(["Y", "N"], page.Value.Items.Select(r => r.ActiveInd));
    }

    [Fact]
    public async Task Warehouse_read_by_key_fills_every_column_and_the_display_names()
    {
        var dapper = Employees()
            .Add("warehouse",
                ("whse_id", 5), ("whse_location", "DALLAS"), ("whse_desc", "Dallas Depot"), ("whse_addr_1", "1 Main St"),
                ("whse_addr_2", "Suite 2"), ("whse_city", "Dallas"), ("whse_state", "TX"), ("whse_zip", "75001"),
                ("whse_phone_num", "5551234"), ("whse_country", "USA"), ("active_ind", "Y"), ("parent_whse_id", 9),
                ("testroom_ind", "N"), ("emp_id", 7), ("depot_ind", "Y"), ("comments", "Note"), ("last_update_userid", 7),
                ("last_update_dt", Updated), ("curr_timestamp", Version))
            .Add("warehouse", ("whse_id", 9), ("whse_desc", "Parent"), ("parent_whse_id", new TypedNull(typeof(int))), ("emp_id", new TypedNull(typeof(int))));
        using var context = TestModel.CreateContext();

        var row = await new WarehouseReadRepository(context, dapper).GetByKeyAsync<WarehouseDto>([5]);

        Assert.NotNull(row);
        Assert.Equal(5, row.WhseId);
        Assert.Equal("DALLAS", row.WhseLocation);
        Assert.Equal("Dallas Depot", row.WhseDesc);
        Assert.Equal("1 Main St", row.WhseAddr1);
        Assert.Equal("Suite 2", row.WhseAddr2);
        Assert.Equal("Dallas", row.WhseCity);
        Assert.Equal("TX", row.WhseState);
        Assert.Equal("75001", row.WhseZip);
        Assert.Equal("5551234", row.WhsePhoneNum);
        Assert.Equal("USA", row.WhseCountry);
        Assert.Equal("Y", row.ActiveInd);
        Assert.Equal(9, row.ParentWhseId);
        Assert.Equal("N", row.TestroomInd);
        Assert.Equal(7, row.EmpId);
        Assert.Equal("Y", row.DepotInd);
        Assert.Equal("Note", row.Comments);
        Assert.Equal(7, row.LastUpdateUserId);
        Assert.Equal(Updated, row.LastUpdateDt);
        Assert.Equal(Version, row.RowVersion);
        Assert.Equal("Doe, John", row.EmployeeName);
        Assert.Equal("Parent", row.ParentWhseDesc);
        Assert.Equal("7 - Doe, John", row.LastUpdateUserName);
    }

    [Fact]
    public async Task Warehouse_facts_are_filled_from_their_aliases()
    {
        var dapper = new TableDapperContext().Add("warehouse",
            ("whse_id", 2), ("active_ind", "N"), ("emp_id", (int?)5), ("parent_whse_id", (int?)1));

        var facts = await new WarehouseQueries(dapper).FindWarehouseAsync(2);

        Assert.Equal(new WarehouseFacts(2, "N", 5, 1), facts);
    }

    [Fact]
    public async Task Sub_warehouses_and_parent_warehouses_are_filled_from_their_aliases()
    {
        var dapper = new TableDapperContext().Add("warehouse",
            ("whse_id", 99), ("whse_desc", "TEST ROOM"), ("testroom_ind", "Y"), ("whse_phone_num", "5551234"),
            ("whse_addr_1", "1 Main St"), ("whse_city", "Dallas"), ("whse_state", "TX"), ("whse_zip", "75001"));
        var queries = new WarehouseQueries(dapper);

        Assert.Equal([new SubWarehouseDto(99, "TEST ROOM", "Y", "5551234")], await queries.GetSubWarehousesAsync(1));
        Assert.Equal([new ParentWarehouseOption(99, "TEST ROOM", "1 Main St", "Dallas", "TX", "75001")], await queries.GetParentWarehousesAsync());
    }

    [Fact]
    public async Task Employee_country_and_state_options_are_filled_from_their_aliases()
    {
        var dapper = Employees()
            .Add("country", ("country", "USA"), ("country_name", "United States"), ("zip_mask", "00000"), ("phone_mask", "(000) 000-0000"), ("state_req_ind", "Y"))
            .Add("state", ("state", "TX"), ("state_name", "Texas"), ("country", "USA"));
        var queries = new WarehouseQueries(dapper);

        var employee = Assert.Single(await queries.GetEmployeesAsync());
        Assert.Equal(7, employee.EmpId);
        Assert.Equal("TE", employee.EmpTypeCd);
        Assert.Equal("Y", employee.ActiveInd);
        Assert.False(string.IsNullOrEmpty(employee.EmpName));
        Assert.Equal([new WarehouseCountryOption("USA", "United States", "00000", "(000) 000-0000", "Y")], await queries.GetCountriesAsync());
        Assert.Equal([new WarehouseStateOption("TX", "Texas", "USA")], await queries.GetStatesAsync("USA"));
    }

    [Fact]
    public async Task Employee_facts_and_bin_options_are_read()
    {
        var dapper = Employees().Add("bin", ("rack", "A"), ("upright", (byte)3), ("shelf", "B"));
        var queries = new WarehouseQueries(dapper);

        Assert.Equal(["TE"], (await queries.FindEmployeeAsync(7))!.TypeCodes);
        Assert.Equal([new BinLocationOption("A", 3, "B")], await queries.GetBinLocationsAsync(null, null));
        Assert.Equal(["A"], await queries.GetBinRacksAsync());
        Assert.Equal([(byte)3], await queries.GetBinUprightsAsync());
        Assert.Equal(["B"], await queries.GetBinShelvesAsync());
        Assert.True(await queries.BinExistsAsync("A", 3, "B"));
    }
}
