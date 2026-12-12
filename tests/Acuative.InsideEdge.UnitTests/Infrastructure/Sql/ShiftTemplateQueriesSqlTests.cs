using Acuative.InsideEdge.Application.Setup.Scheduling.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Scheduling.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>Every command of the Shift Template screen (reads and the usp_ShiftTemplate_Save writes), checked against Baselines/ShiftTemplateQueries.sql.txt.</summary>
public sealed class ShiftTemplateQueriesSqlTests
{
    private static readonly string[] SortKeys =
    [
        ShiftTechnicianSort.EmployeeId, ShiftTechnicianSort.FullName, ShiftTechnicianSort.City, ShiftTechnicianSort.State,
        ShiftTechnicianSort.Zip, ShiftTechnicianSort.Country, ShiftTechnicianSort.ActiveIndicator, ShiftTechnicianSort.ConsultantIndicator,
        ShiftTechnicianSort.Zone, ShiftTechnicianSort.TitleDescription, "notAColumn",
    ];

    private static readonly byte[] Version = [0, 0, 0, 0, 0, 1, 2, 3];

    private static readonly DateTime Now = new(2026, 9, 24, 15, 19, 15);

    private static readonly ShiftParameterValues Parameter = new(1.5m, 2m, 3.25m, 0.5m, "08:00", "17:00", 0.25m, 1m, 0.62m, 45m, 67.5m);

    private static readonly ShiftTemplateValues Template = new(
        new DateTime(2026, 5, 4, 13, 14, 15), new DateTime(2026, 12, 31), "WKLY", "07:30", "16:30", 2m, 1.5m, 3m, 0.25m, 0.62m, 45m, 67.5m, 0.5m, 1m);

    [Fact]
    public async Task Shift_template_sql_matches_its_baseline()
    {
        var baseline = new SqlBaseline("ShiftTemplateQueries");

        await baseline.RunAsync("technicians: defaults", (d, c) => Queries(c).GetTechniciansAsync(null, null, 1, 50), 0);
        await baseline.RunAsync("technicians: one employee, page 2 of 25", (d, c) => Queries(c).GetTechniciansAsync(15, null, 2, 25), 0);
        foreach (var key in SortKeys)
        {
            await baseline.RunAsync($"technicians: sorted by {key}", (d, c) => Queries(c).GetTechniciansAsync(null, new ShiftTechnicianSort(key, false), 1, 50), 0);
            await baseline.RunAsync($"technicians: sorted by {key} descending", (d, c) => Queries(c).GetTechniciansAsync(null, new ShiftTechnicianSort(key, true), 1, 50), 0);
        }

        await baseline.RunAsync("technician", (d, c) => Queries(c).FindTechnicianAsync(15));
        await baseline.RunAsync("technicians among: none asked", (d, c) => Queries(c).FilterTechniciansAsync([]));
        await baseline.RunAsync("technicians among", (d, c) => Queries(c).FilterTechniciansAsync([15, 16]));
        await baseline.RunAsync("360 valid indicator", (d, c) => Queries(c).FindArsValidIndicatorAsync(15));
        await baseline.RunAsync("parameter", (d, c) => Queries(c).FindParameterAsync(15));
        await baseline.RunAsync("templates", (d, c) => Queries(c).GetTemplatesAsync(15));
        await baseline.RunAsync("recurrences", (d, c) => Queries(c).GetActiveRecurrencesAsync());
        await baseline.RunAsync("parameter insert", (d, c) => Queries(c).InsertParameterAsync(15, Parameter, 99), Now, SqlBaseline.Rows(new { curr_timestamp = Version }));
        await baseline.RunAsync("parameter update", (d, c) => Queries(c).UpdateParameterAsync(15, Parameter, Version, 99), 1);
        await baseline.RunAsync("parameter update: changed by another user", (d, c) => Queries(c).UpdateParameterAsync(15, Parameter, Version, 99));
        await baseline.RunAsync("360 valid indicator update", (d, c) => Queries(c).SetArsValidIndicatorAsync(15, "Y", 99));
        await baseline.RunAsync("template insert", (d, c) => Queries(c).InsertTemplateAsync(15, Template, 99), Now, SqlBaseline.Rows(new { emp_shift_id = 7, curr_timestamp = Version }));
        await baseline.RunAsync("template update", (d, c) => Queries(c).UpdateTemplateAsync(15, 7, Template, Version, 99), 1);
        await baseline.RunAsync("template update: changed by another user", (d, c) => Queries(c).UpdateTemplateAsync(15, 7, Template, Version, 99));
        await baseline.RunAsync("template end", (d, c) => Queries(c).EndTemplateAsync(15, 7, new DateTime(2026, 6, 30, 10, 0, 0), Version, 99), 1);
        await baseline.RunAsync("template end: changed by another user", (d, c) => Queries(c).EndTemplateAsync(15, 7, new DateTime(2026, 6, 30), Version, 99));

        baseline.Verify();
    }

    private static ShiftTemplateQueries Queries(AppDbContext context) => new(context);
}
