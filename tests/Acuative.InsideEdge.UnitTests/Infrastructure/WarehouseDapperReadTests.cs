using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Inventory.Queries;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Inventory.Repositories;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

namespace Acuative.InsideEdge.UnitTests.Infrastructure;

/// <summary>
/// Preservation checks for the backend naming cleanup: every Dapper read of the warehouse and warehouse bin screens
/// fills every field of its result type. Sample rows are keyed by legacy column names, so a select alias that does not
/// match a renamed property or constructor parameter shows up here as a default value. The display names come from
/// LINQ queries, which take prepared rows (see <see cref="TestModel.WithRows"/>).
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
        using var context = TestModel.WithRows(TestModel.EmployeeSeven());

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
        using var context = TestModel.WithRows(TestModel.EmployeeSeven());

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
        using var context = TestModel.WithRows(TestModel.EmployeeSeven(), Sql.SqlBaseline.Rows(new { WhseId = 9, WhseDesc = "Parent" }));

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
    public async Task Employee_options_are_filled_from_their_aliases()
    {
        using var context = TestModel.WithRows(SqlBaseline.Rows(new { EmpId = 7, EmpName = "Doe, John", EmpTypeCd = "TE", ActiveInd = "Y" }));
        var queries = new WarehouseQueries(context);

        var employee = Assert.Single(await queries.GetEmployeesAsync());
        Assert.Equal(7, employee.EmpId);
        Assert.Equal("TE", employee.EmpTypeCd);
        Assert.Equal("Y", employee.ActiveInd);
        Assert.False(string.IsNullOrEmpty(employee.EmpName));
    }

    [Fact]
    public async Task Employee_facts_hold_the_employee_types()
    {
        using var context = TestModel.WithRows(true, SqlBaseline.Rows(new { EmpTypeCd = "TE" }));

        var facts = await new WarehouseQueries(context).FindEmployeeAsync(7);

        Assert.Equal(["TE"], facts!.TypeCodes);
    }
}
