using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>Every read of the Employee Skill Assignment screen against a local copy of the legacy database (see <see cref="ResultSnapshot"/>).</summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class EmployeeSkillQueriesDatabaseTests
{
    [LocalDatabaseFact]
    public async Task Employee_skill_reads_return_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new EmployeeSkillQueries(db.Context);
        var snapshot = new ResultSnapshot("EmployeeSkillQueries");

        var skills = await db.QueryAsync<string>(
            "SELECT TOP (5) RTRIM([emp_skill_cd]) FROM [dbo].[emp_emp_skill_set] GROUP BY [emp_skill_cd] ORDER BY COUNT(*) DESC, [emp_skill_cd];");
        var employees = await db.QueryAsync<int>(
            "SELECT TOP (6) s.[emp_id] FROM [dbo].[emp_emp_skill_set] s JOIN [dbo].[employee] e ON e.[emp_id] = s.[emp_id] " +
            "WHERE e.[active_ind] = 'Y' GROUP BY s.[emp_id] ORDER BY COUNT(*) DESC, s.[emp_id];");
        var types = await db.QueryAsync<string>(
            "SELECT TOP (3) RTRIM([emp_type_cd]) FROM [dbo].[emp_emp_type] GROUP BY [emp_type_cd] ORDER BY COUNT(*) DESC, [emp_type_cd];");
        var regions = await db.QueryAsync<int>(
            "SELECT TOP (3) CAST([zone] AS int) FROM [dbo].[employee] WHERE [active_ind] = 'Y' AND [zone] IS NOT NULL GROUP BY [zone] ORDER BY COUNT(*) DESC, [zone];");
        var zones = await db.QueryAsync<int>(
            "SELECT TOP (3) CAST([dispatch_zone] AS int) FROM [dbo].[employee] WHERE [active_ind] = 'Y' AND [dispatch_zone] IS NOT NULL GROUP BY [dispatch_zone] ORDER BY COUNT(*) DESC, [dispatch_zone];");
        Assert.NotEmpty(skills);
        Assert.NotEmpty(employees);

        var none = new EmployeeSkillFilter(null, null, null, null, null);
        snapshot.Add("assignments", await queries.GetAssignmentsAsync(none, 1, 50));
        snapshot.Add("assignments page 4 of 25", await queries.GetAssignmentsAsync(none, 4, 25));
        snapshot.Add("candidates", await queries.GetCandidatesAsync(none));
        foreach (var skill in skills.Append("ZZ"))
        {
            snapshot.Add($"assignments of skill {skill}", await queries.GetAssignmentsAsync(none with { SkillCode = skill }, 1, 100));
            snapshot.Add($"candidates of skill {skill}", await queries.GetCandidatesAsync(none with { SkillCode = skill }));
        }

        foreach (var employeeId in employees)
        {
            snapshot.Add($"assignments of employee {employeeId}", await queries.GetAssignmentsAsync(none with { EmployeeId = employeeId }, 1, 50));
            snapshot.Add($"employee {employeeId}", await queries.FindEmployeeAsync(employeeId));
        }

        foreach (var type in types)
        {
            snapshot.Add($"assignments of type {type}", await queries.GetAssignmentsAsync(none with { EmployeeTypeCode = type }, 1, 50));
            snapshot.Add($"candidates of type {type} for {skills[0]}", await queries.GetCandidatesAsync(none with { EmployeeTypeCode = type, SkillCode = skills[0] }));
        }

        foreach (var region in regions)
        {
            snapshot.Add($"assignments in region {region}", await queries.GetAssignmentsAsync(none with { Region = region }, 1, 50));
        }

        foreach (var zone in zones)
        {
            snapshot.Add($"assignments in dispatch zone {zone}", await queries.GetAssignmentsAsync(none with { DispatchZone = zone }, 1, 50));
            snapshot.Add($"candidates in dispatch zone {zone} for {skills[0]}", await queries.GetCandidatesAsync(none with { DispatchZone = zone, SkillCode = skills[0] }));
        }

        snapshot.Add("every filter", await queries.GetAssignmentsAsync(new EmployeeSkillFilter(employees[0], zones.FirstOrDefault(), regions.FirstOrDefault(), types[0], skills[0]), 1, 50));
        snapshot.Add("skills", await queries.GetSkillsAsync());
        snapshot.Add("active employee ids", await queries.GetActiveEmployeeIdsAsync([.. employees, -1]));
        snapshot.Add("employee -1", await queries.FindEmployeeAsync(-1));

        snapshot.Verify();
    }
}
