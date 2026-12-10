using Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;

namespace Acuative.InsideEdge.UnitTests.Infrastructure;

/// <summary>The select aliases of the Shift Template queries must match the contract records (mapped by constructor, in order).</summary>
public sealed class ShiftTemplateDapperReadTests
{
    private static readonly byte[] Version = [0, 0, 0, 0, 77, 69, 218, 181];

    [Fact]
    public async Task The_technician_list_maps_the_legacy_columns_and_keeps_the_legacy_filter()
    {
        var dapper = new TableDapperContext().Add(
            "employee",
            ("emp_id", 7), ("emp_last_name", "DOE"), ("emp_first_name", "JOHN"), ("emp_city", "DALLAS"), ("emp_state", "TX"), ("emp_zip", "75001"),
            ("emp_country", "US"), ("active_ind", "Y"), ("consultant_ind", "N"), ("zone", 4), ("emp_title_desc", "FIELD TECHNICIAN"));

        var page = await new ShiftTemplateQueries(dapper).GetTechniciansAsync(null, null, 1, 25);

        var technician = Assert.Single(page.Items);
        Assert.Equal(1, page.TotalCount);
        Assert.Equal(
            (7, "DOE", "JOHN", "DALLAS", "TX", "75001", "US", "Y", "N", (int?)4, "FIELD TECHNICIAN"),
            (technician.EmployeeId, technician.LastName, technician.FirstName, technician.City, technician.State, technician.Zip, technician.Country,
                technician.ActiveIndicator, technician.ConsultantIndicator, technician.Zone, technician.TitleDescription));
        Assert.NotNull(technician.FullName);
        Assert.All(dapper.Statements, sql =>
        {
            Assert.Contains("[emp_type_cd] = 'TECH'", sql, StringComparison.Ordinal);
            Assert.Contains("[employment_type_360_valid_ind] = 'Y'", sql, StringComparison.Ordinal);
            Assert.Contains("[emp_shift_template]", sql, StringComparison.Ordinal);
        });
        Assert.Contains("ORDER BY e.[emp_last_name], e.[emp_first_name], e.[emp_id] OFFSET @skip ROWS", dapper.Statements[^1], StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_sort_orders_by_its_column_only()
    {
        var dapper = new TableDapperContext().Add(
            "employee",
            ("emp_id", 7), ("emp_last_name", "DOE"), ("emp_first_name", "JOHN"), ("emp_city", "DALLAS"), ("emp_state", "TX"), ("emp_zip", "75001"),
            ("emp_country", "US"), ("active_ind", "Y"), ("consultant_ind", "N"), ("zone", 4), ("emp_title_desc", "FIELD TECHNICIAN"));

        await new ShiftTemplateQueries(dapper).GetTechniciansAsync(null, new("FullName", true), 1, 25);

        Assert.Contains("ORDER BY e.[emp_last_name] DESC, e.[emp_first_name] DESC, e.[emp_id] OFFSET", dapper.Statements[^1], StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_shift_parameter_maps_its_columns()
    {
        var dapper = new TableDapperContext().Add(
            "emp_shift_param",
            ("emp_id", 7), ("travel_from_hrs", 1.5m), ("travel_to_hrs", 1.25m), ("travel_max_hrs", 3m), ("alt_travel_to_hrs", 1m),
            ("start_time", "08:00"), ("end_time", "17:00"), ("snap_time_hrs", 2m), ("ot_hrs", 2.5m), ("cost_km", 0.25m), ("cost_hrs", 25m),
            ("cost_ot", 37.5m), ("last_update_userid", 10428), ("last_update_dt", new DateTime(2026, 9, 24, 15, 19, 15)), ("emp_last_name", "SHAH"),
            ("curr_timestamp", Version));

        var parameter = await new ShiftTemplateQueries(dapper).FindParameterAsync(7);

        Assert.NotNull(parameter);
        Assert.Equal(
            (7, 1.5m, 1.25m, 3m, 1m, "08:00", "17:00", 2m, 2.5m, 0.25m, 25m, 37.5m, 10428),
            (parameter.EmployeeId, parameter.TravelFromHours, parameter.TravelToHours, parameter.TravelMaxHours, parameter.AlternateTravelToHours,
                parameter.StartTime, parameter.EndTime, parameter.SnapTimeHours, parameter.OvertimeHours, parameter.CostPerKm, parameter.CostPerHour,
                parameter.CostOvertime, parameter.LastUpdateUserId));
        Assert.Equal(Version, parameter.RowVersion);
    }

    [Fact]
    public async Task The_template_rows_and_recurrences_map_their_columns()
    {
        var dapper = new TableDapperContext()
            .Add(
                "emp_shift_template",
                ("emp_shift_id", 3257), ("emp_id", 7), ("sched_start_dt", new DateTime(2024, 1, 30)), ("sched_end_dt", new DateTime(2026, 9, 23)),
                ("recurrence", "FRI"), ("start_time", "08:00"), ("end_time", "17:00"), ("travel_to_hrs", 1.5m), ("travel_from_hrs", 1.25m),
                ("travel_max_hrs", 3m), ("snap_time_hrs", 2m), ("cost_km", 0.25m), ("cost_hrs", 25m), ("cost_ot", 37.5m), ("alt_travel_to_hrs", 1m),
                ("ot_hrs", 2m), ("last_update_userid", 12419), ("last_update_dt", new DateTime(2026, 9, 24, 15, 23, 40)), ("curr_timestamp", Version))
            .Add("emp_shift_recurrence", ("recurrence", "MON"), ("recurrence_desc", "MONDAY (WEEKLY)"));
        var queries = new ShiftTemplateQueries(dapper);

        var row = Assert.Single(await queries.GetTemplatesAsync(7));
        var recurrence = Assert.Single(await queries.GetActiveRecurrencesAsync());

        Assert.Equal(
            (3257, 7, new DateTime(2024, 1, 30), (DateTime?)new DateTime(2026, 9, 23), "FRI", "08:00", "17:00", 1.5m, 1.25m, 3m, 2m),
            (row.TemplateId, row.EmployeeId, row.StartDate, row.EndDate, row.Recurrence, row.StartTime, row.EndTime, row.TravelToHours,
                row.TravelFromHours, row.TravelMaxHours, row.SnapTimeHours));
        Assert.Equal((0.25m, 25m, 37.5m, 1m, 2m, 12419), (row.CostPerKm, row.CostPerHour, row.CostOvertime, row.AlternateTravelToHours, row.OvertimeHours, row.LastUpdateUserId));
        Assert.Equal(("MON", "MONDAY (WEEKLY)"), (recurrence.Code, recurrence.Description));
    }
}
