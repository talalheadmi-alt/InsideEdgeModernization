using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Security.Queries;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// Every read of the Maintain > System > Security screens (roles, menus, operations, role permissions, role employees,
/// form permission) against a local copy of the legacy database, compared with the rows the same reads returned before
/// a change (see <see cref="ResultSnapshot"/>). Inputs are picked from the data by plain lookups that do not use the
/// code under test. Reads only, inside a transaction that is rolled back.
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class SecurityQueriesDatabaseTests
{
    [LocalDatabaseFact]
    public async Task Security_reads_return_the_recorded_rows()
    {
        await using var db = await LocalDatabase.OpenAsync();
        var queries = new SecurityQueries(db.Dapper, db.Context);
        var snapshot = new ResultSnapshot("SecurityQueries");

        var roles = await db.QueryAsync<int>(
            "SELECT [role_id] FROM (SELECT TOP (4) [role_id] FROM [dbo].[role] ORDER BY [role_id]) f " +
            "UNION SELECT [role_id] FROM (SELECT TOP (3) [role_id] FROM [dbo].[role_emp] GROUP BY [role_id] ORDER BY COUNT(*) DESC, [role_id]) e " +
            "UNION SELECT [role_id] FROM (SELECT TOP (2) r.[role_id] FROM [dbo].[role] r WHERE NOT EXISTS (SELECT 1 FROM [dbo].[role_emp] x WHERE x.[role_id] = r.[role_id]) ORDER BY r.[role_id]) n " +
            "UNION SELECT [role_id] FROM (SELECT TOP (2) [role_id] FROM [dbo].[role] WHERE [active_ind] <> 'Y' ORDER BY [role_id]) i " +
            "ORDER BY [role_id];");
        var menus = await db.QueryAsync<int>(
            "SELECT [menu_id] FROM (SELECT TOP (5) [menu_id] FROM [dbo].[menu] ORDER BY [menu_id]) f " +
            "UNION SELECT [menu_id] FROM [dbo].[menu] WHERE [parent_menu_id] = [menu_id] " +
            "UNION SELECT [menu_id] FROM (SELECT TOP (3) [parent_menu_id] AS [menu_id] FROM [dbo].[menu] WHERE [parent_menu_id] IS NOT NULL GROUP BY [parent_menu_id] ORDER BY COUNT(*) DESC, [parent_menu_id]) p " +
            "UNION SELECT [menu_id] FROM (SELECT TOP (2) [menu_id] FROM [dbo].[menu] WHERE [parent_menu_id] IS NULL ORDER BY [menu_id]) r " +
            "UNION SELECT [menu_id] FROM (SELECT TOP (2) m.[menu_id] FROM [dbo].[menu] m WHERE NOT EXISTS (SELECT 1 FROM [dbo].[operation] o WHERE o.[menu_id] = m.[menu_id] AND o.[oper_name] = m.[menu_name]) ORDER BY m.[menu_id]) w " +
            "UNION SELECT [menu_id] FROM (SELECT TOP (2) [menu_id] FROM [dbo].[menu] WHERE [menu_desc] IS NULL OR [active_ind] <> 'Y' OR [display_ind] <> 'Y' ORDER BY [menu_id]) d " +
            "ORDER BY [menu_id];");
        var operations = await db.QueryAsync<int>(
            "SELECT [oper_id] FROM (SELECT TOP (5) [oper_id] FROM [dbo].[operation] ORDER BY [oper_id]) f " +
            "UNION SELECT [oper_id] FROM (SELECT TOP (3) o.[oper_id] FROM [dbo].[operation] o WHERE o.[menu_id] IS NULL OR NOT EXISTS (SELECT 1 FROM [dbo].[menu] m WHERE m.[menu_id] = o.[menu_id]) ORDER BY o.[oper_id]) n " +
            "UNION SELECT [oper_id] FROM (SELECT TOP (3) o.[oper_id] FROM [dbo].[operation] o INNER JOIN [dbo].[menu] m ON m.[menu_id] = o.[menu_id] WHERE o.[oper_name] <> m.[menu_name] ORDER BY o.[oper_id]) x " +
            "UNION SELECT [oper_id] FROM (SELECT TOP (2) [oper_id] FROM [dbo].[operation] WHERE [active_ind] IS NULL OR [active_ind] <> 'Y' ORDER BY [oper_id]) i " +
            "ORDER BY [oper_id];");
        var roleNames = await db.QueryAsync<(int Id, string Name)>("SELECT TOP (3) CAST([role_id] AS int), [role_name] FROM [dbo].[role] ORDER BY [role_id];");
        var menuNames = await db.QueryAsync<(int Id, string Name)>("SELECT TOP (3) CAST([menu_id] AS int), [menu_name] FROM [dbo].[menu] ORDER BY [menu_id];");
        var operationNames = await db.QueryAsync<(int Id, string Name)>("SELECT TOP (3) [oper_id], [oper_name] FROM [dbo].[operation] ORDER BY [oper_id];");
        var employees = await db.QueryAsync<int>(
            "SELECT [emp_id] FROM (SELECT TOP (4) [emp_id] FROM [dbo].[role_emp] GROUP BY [emp_id] ORDER BY COUNT(*) DESC, [emp_id]) m " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (2) e.[emp_id] FROM [dbo].[employee] e WHERE NOT EXISTS (SELECT 1 FROM [dbo].[role_emp] r WHERE r.[emp_id] = e.[emp_id]) ORDER BY e.[emp_id]) n " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (2) [emp_id] FROM [dbo].[employee] WHERE [active_ind] <> 'Y' ORDER BY [emp_id]) i " +
            "UNION SELECT [emp_id] FROM (SELECT TOP (2) [emp_id] FROM [dbo].[employee] WHERE [active_ind] = 'Y' ORDER BY [emp_id]) a " +
            "ORDER BY [emp_id];");
        var types = await db.QueryAsync<string>("SELECT TOP (3) RTRIM([emp_type_cd]) FROM [dbo].[emp_emp_type] GROUP BY [emp_type_cd] ORDER BY COUNT(*) DESC, RTRIM([emp_type_cd]);");
        var titles = await db.QueryAsync<string>(
            "SELECT TOP (3) RTRIM([emp_title_cd]) FROM [dbo].[employee] WHERE [active_ind] = 'Y' AND [emp_title_cd] IS NOT NULL GROUP BY [emp_title_cd] ORDER BY COUNT(*) DESC, RTRIM([emp_title_cd]);");
        var formPermissions = await db.QueryAsync<(int EmployeeId, string MenuName)>(
            "SELECT TOP (12) x.[emp_id], x.[menu_name] FROM (SELECT DISTINCT re.[emp_id], m.[menu_name], p.[permission_ind] FROM [dbo].[role_emp] re " +
            "INNER JOIN [dbo].[role_oper_perm] p ON p.[role_id] = re.[role_id] INNER JOIN [dbo].[operation] o ON o.[oper_id] = p.[oper_id] " +
            "INNER JOIN [dbo].[menu] m ON m.[menu_id] = o.[menu_id] AND o.[oper_name] = m.[menu_name]) x " +
            "ORDER BY ROW_NUMBER() OVER (PARTITION BY x.[permission_ind] ORDER BY x.[emp_id], x.[menu_name]), x.[permission_ind];");
        Assert.NotEmpty(roles);
        Assert.NotEmpty(menus);
        Assert.NotEmpty(operations);
        Assert.NotEmpty(employees);
        Assert.NotEmpty(formPermissions);

        // Roles
        snapshot.Add("roles", await queries.GetRolesAsync());
        snapshot.Add("role options", await queries.GetRoleOptionsAsync());
        foreach (var roleId in roles.Concat([0, -1, 32767, 99999]))
        {
            snapshot.Add($"role {roleId}", await queries.FindRoleAsync(roleId));
        }

        foreach (var (id, name) in roleNames)
        {
            await NameChecks(snapshot, "role", name, id, roleNames[^1].Id, queries.RoleNameExistsAsync);
        }

        await NameChecks(snapshot, "role", "No such role name", null, null, queries.RoleNameExistsAsync);

        // Menus
        snapshot.Add("menus", await queries.GetMenusAsync());
        snapshot.Add("menu options", await queries.GetMenuOptionsAsync());
        foreach (var menuId in menus.Concat([0, -1, 32767, 99999]))
        {
            snapshot.Add($"menu {menuId}", await queries.FindMenuAsync(menuId));
        }

        foreach (var (id, name) in menuNames)
        {
            await NameChecks(snapshot, "menu", name, id, menuNames[^1].Id, queries.MenuNameExistsAsync);
        }

        await NameChecks(snapshot, "menu", "No such menu name", null, null, queries.MenuNameExistsAsync);

        // Operations
        snapshot.Add("operations", await queries.GetOperationsAsync());
        foreach (var operationId in operations.Concat([0, -1, 2147483647]))
        {
            snapshot.Add($"operation {operationId}", await queries.FindOperationAsync(operationId));
        }

        foreach (var (id, name) in operationNames)
        {
            await NameChecks(snapshot, "operation", name, id, operationNames[^1].Id, queries.OperationNameExistsAsync);
        }

        await NameChecks(snapshot, "operation", "No such operation name", null, null, queries.OperationNameExistsAsync);

        // Role permissions, members, candidates, menu tree, employee ids
        foreach (var roleId in roles.Concat([0, 99999]))
        {
            snapshot.Add($"permissions of role {roleId}", await queries.GetRolePermissionsAsync(roleId));
            snapshot.Add($"members of role {roleId}", await queries.GetRoleMembersAsync(roleId));
            snapshot.Add($"menu tree of role {roleId}", await queries.GetRoleMenuTreeAsync(roleId));
            snapshot.Add($"employee ids of role {roleId}", await queries.GetRoleEmployeeIdsAsync(roleId));
        }

        var candidateFilters = new List<(string? FilterBy, string? Code)> { (null, null), (null, types[0]), ("type", null), ("type", ""), ("other", types[0]), ("TYPE", types[0]), ("type", types[0].ToLowerInvariant()), ("type", types[0] + " "), ("type", "NONE") };
        candidateFilters.AddRange(types.Select(type => ((string?)"type", (string?)type)));
        candidateFilters.AddRange(titles.Select(title => ((string?)"title", (string?)title)));
        candidateFilters.Add(("title", "ZZZZZ"));
        candidateFilters.Add(("title", null));
        foreach (var roleId in new[] { roles[0], roles[^1], 99999 })
        {
            foreach (var (filterBy, code) in candidateFilters)
            {
                await Capture(snapshot, $"candidates of role {roleId} by {Show(filterBy)} {Show(code)}", () => queries.GetRoleCandidatesAsync(roleId, filterBy, code));
            }
        }

        await Capture(snapshot, "candidates with a code longer than the column", () => queries.GetRoleCandidatesAsync(roles[0], "title", titles[0] + "XYZ"));
        await Capture(snapshot, "candidates with a filter longer than five characters", () => queries.GetRoleCandidatesAsync(roles[0], "titles", titles[0]));

        // Employees
        snapshot.Add("employee titles", await queries.GetEmployeeTitlesAsync());
        await Capture(snapshot, "active employee ids of no employee", () => queries.GetActiveEmployeeIdsAsync([]));
        await Capture(snapshot, "active employee ids of the picked employees", () => queries.GetActiveEmployeeIdsAsync([.. employees, 0, -5, int.MaxValue]));
        await Capture(snapshot, "active employee ids with duplicates", () => queries.GetActiveEmployeeIdsAsync([employees[^1], employees[^1], employees[0]]));
        foreach (var employeeId in employees.Concat([0, -1]))
        {
            snapshot.Add($"employee {employeeId}", await queries.FindEmployeeAsync(employeeId));
            snapshot.Add($"roles of employee {employeeId}", await queries.GetEmployeeRolesAsync(employeeId));
        }

        // Form permission
        foreach (var (employeeId, menuName) in formPermissions.Distinct())
        {
            snapshot.Add($"form permission {employeeId} '{menuName}'", await queries.GetFormPermissionAsync(employeeId, menuName));
            snapshot.Add($"form permission {employeeId} '{menuName}' upper case", await queries.GetFormPermissionAsync(employeeId, menuName.ToUpperInvariant()));
            snapshot.Add($"form permission {employeeId} '{menuName}' trailing spaces", await queries.GetFormPermissionAsync(employeeId, menuName + "  "));
        }

        snapshot.Add("form permission of an unknown menu", await queries.GetFormPermissionAsync(formPermissions[0].EmployeeId, "No such menu name"));
        snapshot.Add("form permission of an empty menu name", await queries.GetFormPermissionAsync(formPermissions[0].EmployeeId, string.Empty));
        snapshot.Add("form permission of an unknown employee", await queries.GetFormPermissionAsync(0, formPermissions[0].MenuName));
        foreach (var employeeId in employees)
        {
            snapshot.Add($"form permission {employeeId} of the first menu", await queries.GetFormPermissionAsync(employeeId, menuNames[0].Name));
        }

        snapshot.Verify();
    }

    /// <summary>The name check with the name as stored, in other case, with spaces around it, too long, and with the exclusions.</summary>
    private static async Task NameChecks(ResultSnapshot snapshot, string kind, string name, int? ownId, int? otherId, Func<string, int?, CancellationToken, Task<bool>> exists)
    {
        await Capture(snapshot, $"{kind} name '{name}' exists", () => exists(name, null, default));
        await Capture(snapshot, $"{kind} name '{name}' upper case exists", () => exists(name.ToUpperInvariant(), null, default));
        await Capture(snapshot, $"{kind} name '{name}' with trailing spaces exists", () => exists(name + "   ", null, default));
        await Capture(snapshot, $"{kind} name '{name}' with a leading space exists", () => exists(" " + name, null, default));
        await Capture(snapshot, $"{kind} name '{name}' padded past 50 characters exists", () => exists(name.PadRight(50) + "XYZ", null, default));
        await Capture(snapshot, $"{kind} name '{name}' empty exists", () => exists(string.Empty, null, default));
        if (ownId is { } own)
        {
            await Capture(snapshot, $"{kind} name '{name}' exists excluding itself", () => exists(name, own, default));
        }

        if (otherId is { } other)
        {
            await Capture(snapshot, $"{kind} name '{name}' exists excluding {other}", () => exists(name, other, default));
        }

        await Capture(snapshot, $"{kind} name '{name}' exists excluding 0", () => exists(name, 0, default));
    }

    private static string Show(string? value) => value is null ? "null" : $"'{value}'";

    /// <summary>Adds a read's result, or the type and message of the exception it fails with.</summary>
    private static async Task Capture<T>(ResultSnapshot snapshot, string scenario, Func<Task<T>> read)
    {
        try
        {
            snapshot.Add(scenario, await read());
        }
        catch (Exception exception)
        {
            snapshot.Add(scenario, new { Exception = exception.GetType().Name, exception.Message });
        }
    }
}
