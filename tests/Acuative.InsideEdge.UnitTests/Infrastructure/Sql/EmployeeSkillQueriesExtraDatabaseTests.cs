using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// The reads of the Employee Skill Assignment screen beyond <see cref="EmployeeSkillQueriesDatabaseTests"/>: paging
/// edges, unknown, empty and differently cased filter values, filter combinations, inactive employees and skills, and the
/// first employee type and primary phone of an employee (seeded inside the rolled-back transaction).
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class EmployeeSkillQueriesExtraDatabaseTests
{
    private static readonly EmployeeSkillFilter None = new(null, null, null, null, null);

    [LocalDatabaseFact]
    public async Task Employee_skill_edges_return_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new EmployeeSkillQueries(db.Context);
        var snapshot = new ResultSnapshot("EmployeeSkillQueriesExtra");

        var total = (await queries.GetAssignmentsAsync(None, 1, 1)).TotalCount;
        foreach (var (page, pageSize) in new[] { (1, 1), (2, 1), (3, 7), ((total + 49) / 50, 50), ((total + 49) / 50 + 1, 50), (1000, 50) })
        {
            await snapshot.AddOutcomeAsync($"assignments page {page} of {pageSize}", () => queries.GetAssignmentsAsync(None, page, pageSize));
        }

        await snapshot.AddOutcomeAsync("assignments page 0", () => queries.GetAssignmentsAsync(None, 0, 50));
        await snapshot.AddOutcomeAsync("assignments page size 0", () => queries.GetAssignmentsAsync(None, 1, 0));

        var skill = (await db.QueryAsync<string>(
            "SELECT TOP (1) RTRIM([emp_skill_cd]) FROM [dbo].[emp_emp_skill_set] GROUP BY [emp_skill_cd] ORDER BY COUNT(*) DESC, [emp_skill_cd];"))[0];
        var inactiveSkills = await db.QueryAsync<string>(
            "SELECT TOP (3) RTRIM(s.[emp_skill_cd]) FROM [dbo].[emp_skill_set] s WHERE s.[active_ind] <> 'Y' " +
            "ORDER BY (SELECT COUNT(*) FROM [dbo].[emp_emp_skill_set] x WHERE x.[emp_skill_cd] = s.[emp_skill_cd]) DESC, s.[emp_skill_cd];");
        var type = (await db.QueryAsync<string>(
            "SELECT TOP (1) RTRIM([emp_type_cd]) FROM [dbo].[emp_emp_type] GROUP BY [emp_type_cd] ORDER BY COUNT(*) DESC, [emp_type_cd];"))[0];
        var region = (await db.QueryAsync<int>(
            "SELECT TOP (1) CAST([zone] AS int) FROM [dbo].[employee] WHERE [active_ind] = 'Y' AND [zone] IS NOT NULL GROUP BY [zone] ORDER BY COUNT(*) DESC, [zone];"))[0];
        var zone = (await db.QueryAsync<int>(
            "SELECT TOP (1) CAST([dispatch_zone] AS int) FROM [dbo].[employee] WHERE [active_ind] = 'Y' AND [dispatch_zone] IS NOT NULL GROUP BY [dispatch_zone] ORDER BY COUNT(*) DESC, [dispatch_zone];"))[0];

        foreach (var code in inactiveSkills.Concat([skill.ToLowerInvariant(), skill + " ", skill + "XYZ", string.Empty, " "]))
        {
            await snapshot.AddOutcomeAsync($"assignments of skill '{code}'", () => queries.GetAssignmentsAsync(None with { SkillCode = code }, 1, 30));
            await snapshot.AddOutcomeAsync($"candidates of skill '{code}' in region {region}", () => queries.GetCandidatesAsync(None with { SkillCode = code, Region = region }));
        }

        foreach (var code in new[] { type.ToLowerInvariant(), type + " ", type + "XYZ", "ZZZZ", string.Empty })
        {
            await snapshot.AddOutcomeAsync($"assignments of type '{code}'", () => queries.GetAssignmentsAsync(None with { EmployeeTypeCode = code }, 1, 20));
            await snapshot.AddOutcomeAsync($"candidates of type '{code}' for {skill}", () => queries.GetCandidatesAsync(None with { EmployeeTypeCode = code, SkillCode = skill, Region = region }));
        }

        snapshot.Add("assignments in unknown region", await queries.GetAssignmentsAsync(None with { Region = -1 }, 1, 10));
        snapshot.Add("assignments in unknown dispatch zone", await queries.GetAssignmentsAsync(None with { DispatchZone = -1 }, 1, 10));
        snapshot.Add("candidates in unknown region", await queries.GetCandidatesAsync(None with { Region = -1, SkillCode = skill }));
        snapshot.Add($"candidates in region {region}, no skill", await queries.GetCandidatesAsync(None with { Region = region }));
        snapshot.Add($"candidates in region {region} and zone {zone} of type {type} for {skill}",
            await queries.GetCandidatesAsync(new EmployeeSkillFilter(null, zone, region, type, skill)));
        snapshot.Add($"assignments in region {region} and zone {zone} of type {type}",
            await queries.GetAssignmentsAsync(new EmployeeSkillFilter(null, zone, region, type, null), 1, 40));
        snapshot.Add($"assignments of type {type} for {skill}", await queries.GetAssignmentsAsync(None with { EmployeeTypeCode = type, SkillCode = skill }, 2, 10));

        // Employees: with and without the skill, inactive (filtered out), without phone, title, region or type.
        var employees = await db.QueryAsync<int>(
            "SELECT [emp_id] FROM (SELECT TOP (2) s.[emp_id] FROM [dbo].[emp_emp_skill_set] s JOIN [dbo].[employee] e ON e.[emp_id] = s.[emp_id] WHERE e.[active_ind] <> 'Y' ORDER BY s.[emp_id] DESC) a " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (2) e.[emp_id] FROM [dbo].[employee] e WHERE e.[active_ind] = 'Y' AND NOT EXISTS (SELECT 1 FROM [dbo].[emp_emp_skill_set] s WHERE s.[emp_id] = e.[emp_id]) ORDER BY e.[emp_id]) b " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (2) e.[emp_id] FROM [dbo].[employee] e WHERE e.[active_ind] = 'Y' AND NOT EXISTS (SELECT 1 FROM [dbo].[emp_phone_num] p WHERE p.[emp_id] = e.[emp_id] AND p.[emp_phone_type_cd] = 'PRI') ORDER BY e.[emp_id] DESC) c " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (2) e.[emp_id] FROM [dbo].[employee] e WHERE e.[active_ind] = 'Y' AND (e.[emp_title_cd] IS NULL OR e.[zone] IS NULL OR e.[dispatch_zone] IS NULL) ORDER BY e.[emp_id]) d " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (2) e.[emp_id] FROM [dbo].[employee] e WHERE NOT EXISTS (SELECT 1 FROM [dbo].[emp_emp_type] t WHERE t.[emp_id] = e.[emp_id]) ORDER BY e.[emp_id] DESC) f " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (2) e.[emp_id] FROM [dbo].[employee] e WHERE e.[active_ind] = 'Y' AND NOT EXISTS (SELECT 1 FROM [dbo].[country] c WHERE c.[country] = e.[emp_country]) ORDER BY e.[emp_id]) g ORDER BY 1;");
        foreach (var employeeId in employees.Append(0))
        {
            snapshot.Add($"assignments of employee {employeeId}", await queries.GetAssignmentsAsync(None with { EmployeeId = employeeId }, 1, 20));
            snapshot.Add($"candidates {employeeId}, no skill", await queries.GetCandidatesAsync(None with { EmployeeId = employeeId }));
            snapshot.Add($"candidates {employeeId} for {skill}", await queries.GetCandidatesAsync(None with { EmployeeId = employeeId, SkillCode = skill }));
            snapshot.Add($"employee {employeeId}", await queries.FindEmployeeAsync(employeeId));
        }

        snapshot.Add("active employee ids (none)", await queries.GetActiveEmployeeIdsAsync([]));
        snapshot.Add("active employee ids", await queries.GetActiveEmployeeIdsAsync([.. employees, 0, -1]));

        snapshot.Verify();
    }

    [LocalDatabaseFact]
    public async Task Seeded_first_type_and_primary_phone_return_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new EmployeeSkillQueries(db.Context);
        var snapshot = new ResultSnapshot("EmployeeSkillQueriesExtra.Seeded");

        // An active employee with a skill, one employee type above the lowest code, and a primary phone.
        var employee = (await db.QueryAsync<(int EmployeeId, string TypeCode, string SkillCode, int UserId)>(
            "SELECT TOP (1) e.[emp_id], t.[emp_type_cd], s.[emp_skill_cd], t.[last_update_userid] FROM [dbo].[employee] e " +
            "JOIN [dbo].[emp_emp_type] t ON t.[emp_id] = e.[emp_id] " +
            "JOIN [dbo].[emp_emp_skill_set] s ON s.[emp_id] = e.[emp_id] " +
            "WHERE e.[active_ind] = 'Y' AND t.[emp_type_cd] > (SELECT MIN([emp_type_cd]) FROM [dbo].[emp_type]) " +
            "AND (SELECT COUNT(*) FROM [dbo].[emp_emp_type] x WHERE x.[emp_id] = e.[emp_id]) = 1 " +
            "AND EXISTS (SELECT 1 FROM [dbo].[emp_phone_num] p WHERE p.[emp_id] = e.[emp_id] AND p.[emp_phone_type_cd] = 'PRI') " +
            "ORDER BY e.[emp_id], s.[emp_skill_cd];"))[0];
        var withoutPhone = (await db.QueryAsync<(int EmployeeId, int UserId)>(
            "SELECT TOP (1) e.[emp_id], e.[last_update_userid] FROM [dbo].[employee] e WHERE e.[active_ind] = 'Y' " +
            "AND NOT EXISTS (SELECT 1 FROM [dbo].[emp_phone_num] p WHERE p.[emp_id] = e.[emp_id]) ORDER BY e.[emp_id];"))[0];

        var mine = None with { EmployeeId = employee.EmployeeId };
        var theirs = None with { EmployeeId = withoutPhone.EmployeeId };
        snapshot.Add("before: assignments", await queries.GetAssignmentsAsync(mine, 1, 20));
        snapshot.Add("before: candidates", await queries.GetCandidatesAsync(mine));
        snapshot.Add("before: employee", await queries.FindEmployeeAsync(employee.EmployeeId));
        snapshot.Add("before: no phone", await queries.GetCandidatesAsync(theirs));

        // A lower employee type becomes the first; a second primary phone (higher id) is not the one shown.
        await db.Dapper.ExecuteAsync(
            "INSERT INTO [dbo].[emp_emp_type] ([emp_type_cd], [emp_id], [last_update_userid], [last_update_dt]) " +
            "SELECT MIN([emp_type_cd]), @id, @user, '2001-01-01' FROM [dbo].[emp_type];",
            new { id = employee.EmployeeId, user = employee.UserId });
        await db.Dapper.ExecuteAsync(
            "INSERT INTO [dbo].[emp_phone_num] ([emp_phone_num], [emp_phone_type_cd], [emp_id], [last_update_userid], [last_update_dt]) " +
            "VALUES ('0000000000', 'PRI', @id, @user, '2001-01-01');",
            new { id = employee.EmployeeId, user = employee.UserId });
        snapshot.Add("after: assignments", await queries.GetAssignmentsAsync(mine, 1, 20));
        snapshot.Add("after: assignments of the old type", await queries.GetAssignmentsAsync(mine with { EmployeeTypeCode = employee.TypeCode.TrimEnd() }, 1, 20));
        snapshot.Add("after: candidates", await queries.GetCandidatesAsync(mine));
        snapshot.Add("after: candidates for the skill", await queries.GetCandidatesAsync(mine with { SkillCode = employee.SkillCode.TrimEnd() }));
        snapshot.Add("after: employee", await queries.FindEmployeeAsync(employee.EmployeeId));

        // Only a secondary phone, then a primary one with trailing spaces.
        await db.Dapper.ExecuteAsync(
            "INSERT INTO [dbo].[emp_phone_num] ([emp_phone_num], [emp_phone_type_cd], [emp_id], [last_update_userid], [last_update_dt]) " +
            "VALUES ('1111111111', 'SEC', @id, @user, '2001-01-01');",
            new { id = withoutPhone.EmployeeId, user = withoutPhone.UserId });
        snapshot.Add("secondary phone only", await queries.GetCandidatesAsync(theirs));
        await db.Dapper.ExecuteAsync(
            "INSERT INTO [dbo].[emp_phone_num] ([emp_phone_num], [emp_phone_type_cd], [emp_id], [last_update_userid], [last_update_dt]) " +
            "VALUES ('  2222222222   ', 'PRI', @id, @user, '2001-01-01');",
            new { id = withoutPhone.EmployeeId, user = withoutPhone.UserId });
        snapshot.Add("padded primary phone", await queries.GetCandidatesAsync(theirs));

        snapshot.Verify();
    }
}
