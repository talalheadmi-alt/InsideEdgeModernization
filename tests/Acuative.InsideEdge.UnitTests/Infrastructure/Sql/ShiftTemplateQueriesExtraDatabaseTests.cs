using Acuative.InsideEdge.Application.Setup.Scheduling.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Scheduling.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// The reads of the Shift Template screen that <see cref="ShiftTemplateQueriesDatabaseTests"/> leaves out: each branch of
/// the technician filter, paging edges, small pages for every sort key (ties broken by the employee id), the employee
/// filter with a sort, and the technician check with empty, unknown and repeated ids.
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class ShiftTemplateQueriesExtraDatabaseTests
{
    private const string Technician = "EXISTS (SELECT 1 FROM [dbo].[emp_emp_type] t WHERE t.[emp_id] = e.[emp_id] AND t.[emp_type_cd] = 'TECH')";
    private const string ValidEmploymentType =
        "EXISTS (SELECT 1 FROM [dbo].[emp_employment_type] y WHERE y.[emp_employment_type_cd] = e.[emp_employment_type_cd] AND y.[employment_type_360_valid_ind] = 'Y')";
    private const string HasTemplate = "EXISTS (SELECT 1 FROM [dbo].[emp_shift_template] s WHERE s.[emp_id] = e.[emp_id])";

    [LocalDatabaseFact]
    public async Task Shift_template_extra_reads_return_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new ShiftTemplateQueries(db.Context);
        var snapshot = new ResultSnapshot("ShiftTemplateQueriesExtra");

        // Employees of each branch of the technician filter, found by plain lookups.
        var groups = new (string Name, string Condition)[]
        {
            ("inactive technician with a template", $"{Technician} AND ISNULL(e.[active_ind], '') <> 'Y' AND {HasTemplate}"),
            ("inactive technician without a template", $"{Technician} AND ISNULL(e.[active_ind], '') <> 'Y' AND NOT {HasTemplate}"),
            ("active technician valid for 360 without a template", $"{Technician} AND e.[active_ind] = 'Y' AND {ValidEmploymentType} AND NOT {HasTemplate}"),
            ("active technician not valid for 360 without a template", $"{Technician} AND e.[active_ind] = 'Y' AND NOT {ValidEmploymentType} AND NOT {HasTemplate}"),
            ("active technician not valid for 360 with a template", $"{Technician} AND e.[active_ind] = 'Y' AND NOT {ValidEmploymentType} AND {HasTemplate}"),
            ("employee with a template who is not a technician", $"NOT {Technician} AND {HasTemplate}"),
            ("active employee valid for 360 who is not a technician", $"NOT {Technician} AND e.[active_ind] = 'Y' AND {ValidEmploymentType}"),
            ("technician with a blank first or last name", $"{Technician} AND (ISNULL(RTRIM(e.[emp_first_name]), '') = '' OR ISNULL(RTRIM(e.[emp_last_name]), '') = '')"),
            ("technician without a title", $"{Technician} AND NOT EXISTS (SELECT 1 FROM [dbo].[emp_title] x WHERE x.[emp_title_cd] = e.[emp_title_cd])"),
            ("technician with a null zone or city", $"{Technician} AND (e.[zone] IS NULL OR e.[emp_city] IS NULL)"),
            ("employee with a parameter but no template", $"EXISTS (SELECT 1 FROM [dbo].[emp_shift_param] p WHERE p.[emp_id] = e.[emp_id]) AND NOT {HasTemplate}"),
        };

        var all = new List<int>();
        foreach (var (name, condition) in groups)
        {
            var ids = await db.QueryAsync<int>($"SELECT TOP (3) e.[emp_id] FROM [dbo].[employee] e WHERE {condition} ORDER BY e.[emp_id];");
            snapshot.Add($"{name}: count found", ids.Count);
            for (var i = 0; i < ids.Count; i++)
            {
                var id = ids[i];
                all.Add(id);
                snapshot.Add($"{name} #{i}: in the list", await queries.GetTechniciansAsync(id, null, 1, 50));
                snapshot.Add($"{name} #{i}: technician", await queries.FindTechnicianAsync(id));
                snapshot.Add($"{name} #{i}: 360 valid indicator", await queries.FindArsValidIndicatorAsync(id));
                snapshot.Add($"{name} #{i}: parameter", await queries.FindParameterAsync(id));
                snapshot.Add($"{name} #{i}: templates", await queries.GetTemplatesAsync(id));
            }
        }

        // The technician check: empty, unknown only, repeated, and every employee looked up above.
        snapshot.Add("technicians among none", await queries.FilterTechniciansAsync([]));
        snapshot.Add("technicians among unknown ids", await queries.FilterTechniciansAsync([-1, 0, int.MaxValue]));
        snapshot.Add("technicians among looked up employees", (await queries.FilterTechniciansAsync(all)).Order().ToList());
        snapshot.Add("technicians among repeated ids", (await queries.FilterTechniciansAsync([.. all, .. all])).Order().ToList());

        // Paging edges.
        await snapshot.AddOutcomeAsync("page 1 of 1", () => queries.GetTechniciansAsync(null, null, 1, 1));
        await snapshot.AddOutcomeAsync("page 2 of 1", () => queries.GetTechniciansAsync(null, null, 2, 1));
        await snapshot.AddOutcomeAsync("page 1000 of 50", () => queries.GetTechniciansAsync(null, null, 1000, 50));
        await snapshot.AddOutcomeAsync("page 0", () => queries.GetTechniciansAsync(null, null, 0, 50));
        await snapshot.AddOutcomeAsync("page size 0", () => queries.GetTechniciansAsync(null, null, 1, 0));
        await snapshot.AddOutcomeAsync("page 1 of 100000", () => queries.GetTechniciansAsync(null, null, 1, 100000));
        await snapshot.AddOutcomeAsync("unknown employee page 2", () => queries.GetTechniciansAsync(-1, null, 2, 50));

        // Every sort key, small pages (ties on the key are broken by the employee id), with the employee filter too.
        var first = all.Count > 0 ? all[0] : -1;
        foreach (var (label, key) in ShiftTechnicianSort.Keys.Select(k => (k, k)).Append(("notAColumn", "notAColumn")).Append(("empty", string.Empty)).Append(("lower case fullName", "fullname")))
        {
            foreach (var descending in new[] { false, true })
            {
                var sort = new ShiftTechnicianSort(key, descending);
                var direction = descending ? "descending" : "ascending";
                await snapshot.AddOutcomeAsync($"by {label} {direction} page 3 of 7", () => queries.GetTechniciansAsync(null, sort, 3, 7));
                await snapshot.AddOutcomeAsync($"by {label} {direction} last page of 25", async () =>
                {
                    var total = (await queries.GetTechniciansAsync(null, null, 1, 1)).TotalCount;
                    return await queries.GetTechniciansAsync(null, sort, (total + 24) / 25, 25);
                });
                await snapshot.AddOutcomeAsync($"by {label} {direction} for one employee", () => queries.GetTechniciansAsync(first, sort, 1, 50));
            }
        }

        snapshot.Verify();
    }
}
