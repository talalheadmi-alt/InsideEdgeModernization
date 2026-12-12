using Acuative.InsideEdge.Application.Setup.Scheduling.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Scheduling.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>Every read of the Shift Template screen against a local copy of the legacy database (see <see cref="ResultSnapshot"/>).</summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class ShiftTemplateQueriesDatabaseTests
{
    private static readonly string[] SortKeys =
    [
        ShiftTechnicianSort.EmployeeId, ShiftTechnicianSort.FullName, ShiftTechnicianSort.City, ShiftTechnicianSort.State,
        ShiftTechnicianSort.Zip, ShiftTechnicianSort.Country, ShiftTechnicianSort.ActiveIndicator, ShiftTechnicianSort.ConsultantIndicator,
        ShiftTechnicianSort.Zone, ShiftTechnicianSort.TitleDescription, "notAColumn",
    ];

    [LocalDatabaseFact]
    public async Task Shift_template_reads_return_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new ShiftTemplateQueries(db.Context);
        var snapshot = new ResultSnapshot("ShiftTemplateQueries");

        var employees = await db.QueryAsync<int>(
            "SELECT [emp_id] FROM (SELECT TOP (8) [emp_id] FROM [dbo].[emp_shift_template] GROUP BY [emp_id] ORDER BY COUNT(*) DESC, [emp_id]) t " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (5) [emp_id] FROM [dbo].[emp_shift_param] ORDER BY [emp_id] DESC) p " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (4) e.[emp_id] FROM [dbo].[employee] e JOIN [dbo].[emp_emp_type] t ON t.[emp_id] = e.[emp_id] " +
            "WHERE t.[emp_type_cd] = 'TECH' AND NOT EXISTS (SELECT 1 FROM [dbo].[emp_shift_template] s WHERE s.[emp_id] = e.[emp_id]) ORDER BY e.[emp_id]) n " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (3) [emp_id] FROM [dbo].[employee] ORDER BY [emp_id]) f ORDER BY 1;");
        Assert.NotEmpty(employees);

        snapshot.Add("technicians", await queries.GetTechniciansAsync(null, null, 1, 50));
        snapshot.Add("technicians page 6 of 40", await queries.GetTechniciansAsync(null, null, 6, 40));
        foreach (var key in SortKeys)
        {
            // Sorting by EmployeeId fails today (ORDER BY e.[emp_id], e.[emp_id] is SQL error 169): recorded as it is.
            await snapshot.AddAsync($"technicians by {key}", () => queries.GetTechniciansAsync(null, new ShiftTechnicianSort(key, false), 1, 50));
            await snapshot.AddAsync($"technicians by {key} descending", () => queries.GetTechniciansAsync(null, new ShiftTechnicianSort(key, true), 2, 50));
        }

        foreach (var employeeId in employees.Append(-1))
        {
            snapshot.Add($"technician {employeeId} in the list", await queries.GetTechniciansAsync(employeeId, null, 1, 50));
            snapshot.Add($"technician {employeeId}", await queries.FindTechnicianAsync(employeeId));
            snapshot.Add($"360 valid indicator of {employeeId}", await queries.FindArsValidIndicatorAsync(employeeId));
            snapshot.Add($"parameter of {employeeId}", await queries.FindParameterAsync(employeeId));
            snapshot.Add($"templates of {employeeId}", await queries.GetTemplatesAsync(employeeId));
        }

        snapshot.Add("technicians among", await queries.FilterTechniciansAsync([.. employees, -1]));
        snapshot.Add("recurrences", await queries.GetActiveRecurrencesAsync());

        snapshot.Verify();
    }
}
