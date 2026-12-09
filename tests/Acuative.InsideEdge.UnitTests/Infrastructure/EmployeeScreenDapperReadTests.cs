using Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;

namespace Acuative.InsideEdge.UnitTests.Infrastructure;

/// <summary>The select aliases of the employee screen lookups must match the contract records (mapped by constructor).</summary>
public sealed class EmployeeScreenDapperReadTests
{
    [Fact]
    public async Task The_employee_search_combos_map_their_columns()
    {
        var dapper = new TableDapperContext()
            .Add("emp_type", ("emp_type_cd", "TECH"), ("emp_type_desc", "TECHNICIAN"))
            .Add("zone", ("zone", 4), ("zone_desc", "DALLAS"))
            .Add("dispatch_zone", ("dispatch_zone", 12), ("dispatch_zone_desc", "NORTH"));
        var queries = new EmployeeSearchQueries(dapper);

        var type = Assert.Single(await queries.GetEmployeeTypesAsync());
        var region = Assert.Single(await queries.GetRegionsAsync());
        var dispatch = Assert.Single(await queries.GetDispatchZonesAsync());

        Assert.Equal(("TECH", "TECHNICIAN"), (type.Code, type.Description));
        Assert.Equal((4, "DALLAS"), (region.Region, region.Description));
        Assert.Equal((12, "NORTH"), (dispatch.DispatchZone, dispatch.Description));
    }

    [Fact]
    public async Task The_phone_lookups_map_their_columns()
    {
        var dapper = new TableDapperContext()
            .Add("emp_phone_type", ("emp_phone_type_cd", "WRK"), ("emp_phone_type_desc", "Work"))
            .Add("carrier", ("carrier_id", 3), ("carrier_name", "VERIZON"), ("text_msg_addr", "vtext.com"));
        var queries = new EmployeePhoneQueries(dapper);

        var type = Assert.Single(await queries.GetPhoneTypesAsync());
        var carrier = Assert.Single(await queries.GetCarriersAsync());

        Assert.Equal(("WRK", "Work"), (type.Code, type.Description));
        Assert.Equal((3, "VERIZON", "vtext.com"), (carrier.CarrierId, carrier.CarrierName, carrier.TextMessageAddress));
    }

    [Fact]
    public async Task The_skill_list_maps_its_columns_and_keeps_the_active_flag()
    {
        var dapper = new TableDapperContext()
            .Add("emp_skill_set", ("emp_skill_cd", "CAB"), ("emp_skill_desc", "CABLING"), ("active_ind", "Y"))
            .Add("emp_skill_set", ("emp_skill_cd", "OLD"), ("emp_skill_desc", "OLD SKILL"), ("active_ind", "N"));

        var skills = await new EmployeeSkillQueries(dapper).GetSkillsAsync();

        Assert.Equal([("CAB", "Y"), ("OLD", "N")], skills.Select(s => (s.Code, s.ActiveIndicator)));
    }
}
