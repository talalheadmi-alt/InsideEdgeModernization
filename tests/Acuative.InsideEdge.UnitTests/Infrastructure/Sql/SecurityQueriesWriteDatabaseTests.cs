using Acuative.InsideEdge.Application.Setup.Security.Contracts;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Security.Queries;
using Microsoft.Data.SqlClient;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// Every write of the Maintain > System > Security screens against a local copy of the legacy database: the outcome of
/// each call (result, or exception type, message and SQL error number) and the rows read back afterwards, compared with
/// what the same writes did before a change (see <see cref="ResultSnapshot"/>). Each scenario runs in its own
/// transaction, which is always rolled back.
/// </summary>
[Collection(LocalDatabaseCollection.Name)]
public sealed class SecurityQueriesWriteDatabaseTests
{
    private const string RoleColumns =
        "SELECT [role_name], DATALENGTH([role_name]) AS [name_bytes], [role_desc], [comments], [active_ind], [last_update_userid], [last_update_dt], [curr_timestamp] FROM [dbo].[role] ";

    private const string MenuColumns =
        "SELECT [menu_name], DATALENGTH([menu_name]) AS [name_bytes], [menu_desc], [display_menu_name], [parent_menu_id], [display_ind], [active_ind], [last_update_userid], [last_update_dt], [curr_timestamp] FROM [dbo].[menu] ";

    private const string OperationColumns =
        "SELECT [oper_name], DATALENGTH([oper_name]) AS [name_bytes], [active_ind], [last_update_userid], [last_update_dt], [curr_timestamp] FROM [dbo].[operation] ";

    private readonly ResultSnapshot _snapshot = new("SecurityQueriesWrites");

    [LocalDatabaseFact]
    public async Task Security_writes_do_what_they_did_before()
    {
        await Roles();
        await Menus();
        await Operations();
        await Permissions();
        await RoleEmployees();
        _snapshot.Verify();
    }

    // ---- Roles ----

    private async Task Roles()
    {
        var userId = await UserIdAsync();

        await Scenario("role insert, update, stale update, delete", async (db, queries) =>
        {
            var name = await AbsentRoleNameAsync(db, "Parity Role");
            var id = 0;
            await Outcome("role insert", async () => (id = await queries.InsertRoleAsync(new RoleValues(name, "Parity description", "Parity comments", "Y"), userId)) > 0);
            _snapshot.Add("role insert: row", await db.ReadRowsAsync(RoleColumns + "WHERE [role_id] = @id;", new { id }));
            _snapshot.Add("role insert: permissions", await db.ReadRowsAsync(
                "SELECT [oper_id], [permission_ind], [last_update_userid], [last_update_dt] FROM [dbo].[role_oper_perm] WHERE [role_id] = @id ORDER BY [oper_id];", new { id }));
            _snapshot.Add("role insert: permissions missing an operation", await db.ReadRowsAsync(
                "SELECT COUNT(*) AS [missing] FROM [dbo].[operation] o WHERE NOT EXISTS (SELECT 1 FROM [dbo].[role_oper_perm] p WHERE p.[role_id] = @id AND p.[oper_id] = o.[oper_id]);", new { id }));

            var version = await RowVersionAsync(db, "role", "role_id", id);
            await Outcome("role update", () => queries.UpdateRoleAsync(id, new RoleValues(name + " 2", null, null, "N"), version, userId + 1));
            _snapshot.Add("role update: row", await db.ReadRowsAsync(RoleColumns + "WHERE [role_id] = @id;", new { id }));
            await Outcome("role update with the old row version", () => queries.UpdateRoleAsync(id, new RoleValues(name + " 3", "x", "y", "Y"), version, userId));
            _snapshot.Add("role update with the old row version: row", await db.ReadRowsAsync(RoleColumns + "WHERE [role_id] = @id;", new { id }));

            await Outcome("role delete", () => queries.DeleteRoleAsync(id));
            _snapshot.Add("role delete: rows left", await db.ReadRowsAsync(
                "SELECT (SELECT COUNT(*) FROM [dbo].[role] WHERE [role_id] = @id) AS [roles], (SELECT COUNT(*) FROM [dbo].[role_oper_perm] WHERE [role_id] = @id) AS [permissions], " +
                "(SELECT COUNT(*) FROM [dbo].[role_emp] WHERE [role_id] = @id) AS [employees];", new { id }));
            await Outcome("role delete again", () => queries.DeleteRoleAsync(id));
        });

        await Scenario("role insert with empty optional values and trailing spaces", async (db, queries) =>
        {
            var name = await AbsentRoleNameAsync(db, "Parity Spaces");
            var id = 0;
            await Outcome("role insert empty values", async () => (id = await queries.InsertRoleAsync(new RoleValues(name + "   ", "", "", "N"), userId)) > 0);
            _snapshot.Add("role insert empty values: row", await db.ReadRowsAsync(RoleColumns + "WHERE [role_id] = @id;", new { id }));
            await Outcome("role insert of the same name without the spaces", () => queries.InsertRoleAsync(new RoleValues(name, null, null, "Y"), userId));
        });

        await Scenario("role insert at maximum lengths", async (db, queries) =>
        {
            var name = (await AbsentRoleNameAsync(db, "Parity Long")).PadRight(50, 'L');
            var id = 0;
            await Outcome("role insert maximum lengths", async () => (id = await queries.InsertRoleAsync(new RoleValues(name, new string('D', 100), new string('C', 1000), "Y"), userId)) > 0);
            _snapshot.Add("role insert maximum lengths: row", await db.ReadRowsAsync(RoleColumns + "WHERE [role_id] = @id;", new { id }));
        });

        await Scenario("role insert past maximum lengths", async (db, queries) =>
        {
            var name = (await AbsentRoleNameAsync(db, "Parity Longer")).PadRight(55, 'L');
            var id = 0;
            await Outcome("role insert past maximum lengths", async () => (id = await queries.InsertRoleAsync(new RoleValues(name, new string('D', 120), new string('C', 1100), "YY"), userId)) > 0);
            _snapshot.Add("role insert past maximum lengths: row", await db.ReadRowsAsync(RoleColumns + "WHERE [role_id] = @id;", new { id }));
        });

        await Scenario("role insert with a duplicate name", async (db, queries) =>
        {
            var existing = (await db.QueryAsync<string>("SELECT TOP (1) [role_name] FROM [dbo].[role] ORDER BY [role_id];")).Single();
            await Outcome("role insert duplicate name", () => queries.InsertRoleAsync(new RoleValues(existing, null, null, "Y"), userId));
            await Outcome("role insert duplicate name in other case", () => queries.InsertRoleAsync(new RoleValues(existing.ToLowerInvariant(), null, null, "Y"), userId));
            _snapshot.Add("role insert duplicate name: rows with the name", await db.ReadRowsAsync(RoleColumns + "WHERE [role_name] = @existing;", new { existing }));
        });

        await Scenario("role update of an existing role", async (db, queries) =>
        {
            var roles = await db.QueryAsync<int>("SELECT TOP (2) CAST([role_id] AS int) FROM [dbo].[role] ORDER BY [role_id];");
            var (id, neighbour) = (roles[0], roles[1]);
            var neighbourName = (await db.QueryAsync<string>("SELECT [role_name] FROM [dbo].[role] WHERE [role_id] = @neighbour;", new { neighbour })).Single();
            var version = await RowVersionAsync(db, "role", "role_id", id);
            await Outcome("existing role update to a duplicate name", () => queries.UpdateRoleAsync(id, new RoleValues(neighbourName, null, null, "Y"), version, userId));
            await Outcome("existing role update", () => queries.UpdateRoleAsync(id, new RoleValues("Parity Renamed Role", "Parity", null, "Y"), version, userId));
            _snapshot.Add("existing role update: row", await db.ReadRowsAsync(RoleColumns + "WHERE [role_id] = @id;", new { id }));
            _snapshot.Add("existing role update: neighbour", await db.ReadRowsAsync(RoleColumns + "WHERE [role_id] = @neighbour;", new { neighbour }));
            await Outcome("unknown role update", () => queries.UpdateRoleAsync(32000, new RoleValues("Parity Unknown", null, null, "Y"), version, userId));
            await Outcome("existing role update with a zero row version", () => queries.UpdateRoleAsync(neighbour, new RoleValues("Parity Zero", null, null, "Y"), new byte[8], userId));
        });

        await Scenario("role delete of a role with employees", async (db, queries) =>
        {
            var roles = await db.QueryAsync<int>(
                "SELECT TOP (2) CAST([role_id] AS int) FROM [dbo].[role_emp] GROUP BY [role_id] ORDER BY COUNT(*) DESC, [role_id];");
            var (id, neighbour) = (roles[0], roles[1]);
            await Outcome("role with employees delete", () => queries.DeleteRoleAsync(id));
            _snapshot.Add("role with employees delete: rows left", await db.ReadRowsAsync(
                "SELECT r.[role_id] - @id AS [offset], (SELECT COUNT(*) FROM [dbo].[role] x WHERE x.[role_id] = r.[role_id]) AS [roles], " +
                "(SELECT COUNT(*) FROM [dbo].[role_oper_perm] p WHERE p.[role_id] = r.[role_id]) AS [permissions], " +
                "(SELECT COUNT(*) FROM [dbo].[role_emp] e WHERE e.[role_id] = r.[role_id]) AS [employees] FROM (VALUES (@id), (@neighbour)) r ([role_id]) ORDER BY [offset];",
                new { id, neighbour }));
            await Outcome("unknown role delete", () => queries.DeleteRoleAsync(32000));
        });
    }

    // ---- Menus ----

    private async Task Menus()
    {
        var userId = await UserIdAsync();

        await Scenario("menu insert, update, stale update, delete", async (db, queries) =>
        {
            var parent = (await db.QueryAsync<int>("SELECT TOP (1) CAST([menu_id] AS int) FROM [dbo].[menu] WHERE [parent_menu_id] IS NULL ORDER BY [menu_id];")).Single();
            var name = await AbsentNameAsync(db, "Parity Menu");
            var id = 0;
            await Outcome("menu insert", async () => (id = await queries.InsertMenuAsync(new MenuValues(name, "Parity description", "Parity Display", parent, "Y", "Y"), userId)) > 0);
            await ReadMenuAsync(db, "menu insert", id);

            var version = await RowVersionAsync(db, "menu", "menu_id", id);
            await Outcome("menu update", () => queries.UpdateMenuAsync(id, new MenuValues(name + " 2", null, "Parity Display 2", null, "N", "N"), version, userId + 1));
            await ReadMenuAsync(db, "menu update", id);
            await Outcome("menu update with the old row version", () => queries.UpdateMenuAsync(id, new MenuValues(name + " 3", null, "x", null, "Y", "Y"), version, userId));
            await ReadMenuAsync(db, "menu update with the old row version", id);

            await Outcome("menu delete", () => queries.DeleteMenuAsync(id, userId));
            await ReadMenuAsync(db, "menu delete", id);
            await Outcome("menu delete again", () => queries.DeleteMenuAsync(id, userId));
        });

        await Scenario("menu insert with empty values and trailing spaces", async (db, queries) =>
        {
            var name = await AbsentNameAsync(db, "Parity Spaces");
            var id = 0;
            await Outcome("menu insert empty values", async () => (id = await queries.InsertMenuAsync(new MenuValues(name + "  ", "", "", null, "N", "N"), userId)) > 0);
            await ReadMenuAsync(db, "menu insert empty values", id);
        });

        await Scenario("menu insert at maximum lengths", async (db, queries) =>
        {
            var name = (await AbsentNameAsync(db, "Parity Long")).PadRight(50, 'L');
            var id = 0;
            await Outcome("menu insert maximum lengths", async () => (id = await queries.InsertMenuAsync(new MenuValues(name, new string('D', 100), new string('S', 50), null, "Y", "Y"), userId)) > 0);
            await ReadMenuAsync(db, "menu insert maximum lengths", id);
        });

        await Scenario("menu insert past maximum lengths", async (db, queries) =>
        {
            var name = (await AbsentNameAsync(db, "Parity Longer")).PadRight(55, 'L');
            var id = 0;
            await Outcome("menu insert past maximum lengths", async () => (id = await queries.InsertMenuAsync(new MenuValues(name, new string('D', 110), new string('S', 55), null, "YY", "NN"), userId)) > 0);
            await ReadMenuAsync(db, "menu insert past maximum lengths", id);
        });

        await Scenario("menu insert with a duplicate menu name", async (db, queries) =>
        {
            var existing = (await db.QueryAsync<string>("SELECT TOP (1) [menu_name] FROM [dbo].[menu] ORDER BY [menu_id];")).Single();
            await Outcome("menu insert duplicate name", () => queries.InsertMenuAsync(new MenuValues(existing.ToUpperInvariant(), null, "x", null, "Y", "Y"), userId));
            _snapshot.Add("menu insert duplicate name: rows with the name", await db.ReadRowsAsync(MenuColumns + "WHERE [menu_name] = @existing;", new { existing }));
        });

        await Scenario("menu insert with the name of an operation", async (db, queries) =>
        {
            var operationName = (await db.QueryAsync<string>(
                "SELECT TOP (1) o.[oper_name] FROM [dbo].[operation] o WHERE NOT EXISTS (SELECT 1 FROM [dbo].[menu] m WHERE m.[menu_name] = o.[oper_name]) ORDER BY o.[oper_id];")).Single();
            await Outcome("menu insert operation name", () => queries.InsertMenuAsync(new MenuValues(operationName, null, "x", null, "Y", "Y"), userId));
            _snapshot.Add("menu insert operation name: menu rows left", await db.ReadRowsAsync(MenuColumns + "WHERE [menu_name] = @operationName;", new { operationName }));
            _snapshot.Add("menu insert operation name: operation rows", await db.ReadRowsAsync(OperationColumns + "WHERE [oper_name] = @operationName;", new { operationName }));
        });

        await Scenario("menu insert with an unknown parent", async (db, queries) =>
        {
            var name = await AbsentNameAsync(db, "Parity Orphan");
            var id = 0;
            await Outcome("menu insert unknown parent", async () => (id = await queries.InsertMenuAsync(new MenuValues(name, null, "x", 32000, "Y", "Y"), userId)) > 0);
            await ReadMenuAsync(db, "menu insert unknown parent", id);
        });

        await Scenario("menu update of an existing menu", async (db, queries) =>
        {
            var menus = await db.QueryAsync<int>(
                "SELECT TOP (2) CAST(m.[menu_id] AS int) FROM [dbo].[menu] m WHERE EXISTS (SELECT 1 FROM [dbo].[operation] o WHERE o.[menu_id] = m.[menu_id] AND o.[oper_name] = m.[menu_name]) " +
                "AND EXISTS (SELECT 1 FROM [dbo].[operation] o WHERE o.[menu_id] = m.[menu_id] AND o.[oper_name] <> m.[menu_name]) ORDER BY m.[menu_id];");
            var (id, neighbour) = (menus[0], menus[1]);
            var neighbourName = (await db.QueryAsync<string>("SELECT [menu_name] FROM [dbo].[menu] WHERE [menu_id] = @neighbour;", new { neighbour })).Single();
            var version = await RowVersionAsync(db, "menu", "menu_id", id);
            await Outcome("existing menu update to a duplicate name", () => queries.UpdateMenuAsync(id, new MenuValues(neighbourName, null, "x", null, "Y", "Y"), version, userId));
            await ReadMenuAsync(db, "existing menu update to a duplicate name", id);
            version = await RowVersionAsync(db, "menu", "menu_id", id);
            await Outcome("existing menu update", () => queries.UpdateMenuAsync(id, new MenuValues("Parity Renamed Menu", "Parity", "Parity Display", neighbour, "Y", "N"), version, userId));
            await ReadMenuAsync(db, "existing menu update", id);
            await ReadMenuAsync(db, "existing menu update: neighbour", neighbour);
            await Outcome("unknown menu update", () => queries.UpdateMenuAsync(32000, new MenuValues("Parity Unknown", null, "x", null, "Y", "Y"), version, userId));
            await Outcome("existing menu update with a zero row version", () => queries.UpdateMenuAsync(neighbour, new MenuValues("Parity Zero", null, "x", null, "Y", "Y"), new byte[8], userId));
            await ReadMenuAsync(db, "existing menu update with a zero row version", neighbour);
        });

        await Scenario("menu update of a menu without its own operation", async (db, queries) =>
        {
            var id = (await db.QueryAsync<int>(
                "SELECT TOP (1) CAST(m.[menu_id] AS int) FROM [dbo].[menu] m WHERE NOT EXISTS (SELECT 1 FROM [dbo].[operation] o WHERE o.[menu_id] = m.[menu_id] AND o.[oper_name] = m.[menu_name]) ORDER BY m.[menu_id];")).Single();
            var version = await RowVersionAsync(db, "menu", "menu_id", id);
            await Outcome("menu without operation update", () => queries.UpdateMenuAsync(id, new MenuValues("Parity Lonely Menu", null, "x", null, "Y", "Y"), version, userId));
            await ReadMenuAsync(db, "menu without operation update", id);
        });

        await Scenario("menu delete of a menu with operations and children", async (db, queries) =>
        {
            var id = (await db.QueryAsync<int>(
                "SELECT TOP (1) CAST(m.[menu_id] AS int) FROM [dbo].[menu] m WHERE EXISTS (SELECT 1 FROM [dbo].[menu] c WHERE c.[parent_menu_id] = m.[menu_id] AND c.[menu_id] <> m.[menu_id]) " +
                "AND (SELECT COUNT(*) FROM [dbo].[operation] o WHERE o.[menu_id] = m.[menu_id]) > 1 ORDER BY m.[menu_id];")).Single();
            await Outcome("menu with children delete", () => queries.DeleteMenuAsync(id, userId));
            await ReadMenuAsync(db, "menu with children delete", id);
            _snapshot.Add("menu with children delete: children", await db.ReadRowsAsync(MenuColumns + "WHERE [parent_menu_id] = @id ORDER BY [menu_name];", new { id }));
            await Outcome("unknown menu delete", () => queries.DeleteMenuAsync(32000, userId));
        });
    }

    // ---- Operations ----

    private async Task Operations()
    {
        var userId = await UserIdAsync();

        await Scenario("operation insert, update, stale update, delete", async (db, queries) =>
        {
            var menus = await db.QueryAsync<int>("SELECT TOP (2) CAST([menu_id] AS int) FROM [dbo].[menu] ORDER BY [menu_id];");
            var name = await AbsentNameAsync(db, "Parity Operation");
            var id = 0;
            await Outcome("operation insert", async () => (id = await queries.InsertOperationAsync(new OperationValues(menus[0], name, "Y"), userId)) > 0);
            await ReadOperationAsync(db, "operation insert", id);

            var version = await RowVersionAsync(db, "operation", "oper_id", id);
            await Outcome("operation update", () => queries.UpdateOperationAsync(id, new OperationValues(menus[1], name + " 2", "N"), version, userId + 1));
            await ReadOperationAsync(db, "operation update", id);
            await Outcome("operation update with the old row version", () => queries.UpdateOperationAsync(id, new OperationValues(menus[0], name + " 3", "Y"), version, userId));
            await ReadOperationAsync(db, "operation update with the old row version", id);

            await Outcome("operation delete", () => queries.DeleteOperationAsync(id, userId));
            await ReadOperationAsync(db, "operation delete", id);
            await Outcome("operation delete again", () => queries.DeleteOperationAsync(id, userId));
        });

        await Scenario("operation insert with trailing spaces and lengths", async (db, queries) =>
        {
            var menu = (await db.QueryAsync<int>("SELECT TOP (1) CAST([menu_id] AS int) FROM [dbo].[menu] ORDER BY [menu_id];")).Single();
            var id = 0;
            var name = await AbsentNameAsync(db, "Parity Spaces");
            await Outcome("operation insert trailing spaces", async () => (id = await queries.InsertOperationAsync(new OperationValues(menu, name + "  ", "N"), userId)) > 0);
            await ReadOperationAsync(db, "operation insert trailing spaces", id);
            var longName = (await AbsentNameAsync(db, "Parity Long")).PadRight(50, 'L');
            await Outcome("operation insert maximum length", async () => (id = await queries.InsertOperationAsync(new OperationValues(menu, longName, "Y"), userId)) > 0);
            await ReadOperationAsync(db, "operation insert maximum length", id);
            var longerName = (await AbsentNameAsync(db, "Parity Longer")).PadRight(55, 'L');
            await Outcome("operation insert past maximum length", async () => (id = await queries.InsertOperationAsync(new OperationValues(menu, longerName, "YY"), userId)) > 0);
            await ReadOperationAsync(db, "operation insert past maximum length", id);
        });

        await Scenario("operation insert with a duplicate name", async (db, queries) =>
        {
            var (menu, existing) = (await db.QueryAsync<(int, string)>("SELECT TOP (1) CAST([menu_id] AS int), [oper_name] FROM [dbo].[operation] WHERE [menu_id] IS NOT NULL ORDER BY [oper_id];")).Single();
            await Outcome("operation insert duplicate name", () => queries.InsertOperationAsync(new OperationValues(menu, existing.ToLowerInvariant(), "Y"), userId));
            _snapshot.Add("operation insert duplicate name: rows", await db.ReadRowsAsync(OperationColumns + "WHERE [oper_name] = @existing;", new { existing }));
        });

        await Scenario("operation insert with an unknown menu", async (db, queries) =>
        {
            var name = await AbsentNameAsync(db, "Parity Unknown Menu");
            await Outcome("operation insert unknown menu", () => queries.InsertOperationAsync(new OperationValues(32000, name, "Y"), userId));
            _snapshot.Add("operation insert unknown menu: rows", await db.ReadRowsAsync(OperationColumns + "WHERE [oper_name] = @name;", new { name }));
        });

        await Scenario("operation update of an existing operation", async (db, queries) =>
        {
            var operations = await db.QueryAsync<(int Id, int Menu, string Name)>(
                "SELECT TOP (2) o.[oper_id], CAST(o.[menu_id] AS int), o.[oper_name] FROM [dbo].[operation] o INNER JOIN [dbo].[menu] m ON m.[menu_id] = o.[menu_id] " +
                "WHERE o.[oper_name] <> m.[menu_name] ORDER BY o.[oper_id];");
            var (id, menu, _) = operations[0];
            var version = await RowVersionAsync(db, "operation", "oper_id", id);
            await Outcome("existing operation update to a duplicate name", () => queries.UpdateOperationAsync(id, new OperationValues(menu, operations[1].Name, "Y"), version, userId));
            await ReadOperationAsync(db, "existing operation update to a duplicate name", id);
            version = await RowVersionAsync(db, "operation", "oper_id", id);
            await Outcome("existing operation update to an unknown menu", () => queries.UpdateOperationAsync(id, new OperationValues(32000, "Parity Moved", "Y"), version, userId));
            await ReadOperationAsync(db, "existing operation update to an unknown menu", id);
            version = await RowVersionAsync(db, "operation", "oper_id", id);
            await Outcome("existing operation update", () => queries.UpdateOperationAsync(id, new OperationValues(menu, "Parity Renamed Operation", "N"), version, userId));
            await ReadOperationAsync(db, "existing operation update", id);
            await ReadOperationAsync(db, "existing operation update: neighbour", operations[1].Id);
            await Outcome("unknown operation update", () => queries.UpdateOperationAsync(int.MaxValue, new OperationValues(menu, "Parity Unknown", "Y"), version, userId));
            await Outcome("existing operation update with a zero row version", () => queries.UpdateOperationAsync(operations[1].Id, new OperationValues(menu, "Parity Zero", "Y"), new byte[8], userId));
        });

        await Scenario("operation delete of an existing operation", async (db, queries) =>
        {
            var id = (await db.QueryAsync<int>(
                "SELECT TOP (1) o.[oper_id] FROM [dbo].[operation] o INNER JOIN [dbo].[menu] m ON m.[menu_id] = o.[menu_id] WHERE o.[oper_name] <> m.[menu_name] ORDER BY o.[oper_id];")).Single();
            await Outcome("existing operation delete", () => queries.DeleteOperationAsync(id, userId));
            await ReadOperationAsync(db, "existing operation delete", id);
            await Outcome("unknown operation delete", () => queries.DeleteOperationAsync(int.MaxValue, userId));
        });
    }

    // ---- Role permissions ----

    private async Task Permissions()
    {
        var userId = await UserIdAsync();

        await Scenario("permission updates", async (db, queries) =>
        {
            var keys = await db.QueryAsync<(int Role, int Operation)>(
                "SELECT TOP (2) CAST([role_id] AS int), [oper_id] FROM [dbo].[role_oper_perm] WHERE [permission_ind] = 'N' ORDER BY [role_id], [oper_id];");
            var (role, operation) = keys[0];
            const string Columns = "SELECT [role_id], [oper_id], [permission_ind], [last_update_userid], [last_update_dt], [curr_timestamp] FROM [dbo].[role_oper_perm] WHERE [role_id] = @role AND [oper_id] = @operation;";
            var version = await PermissionVersionAsync(db, role, operation);
            await Outcome("permission update to U", () => queries.UpdatePermissionAsync(role, operation, "U", version, userId));
            _snapshot.Add("permission update to U: row", await db.ReadRowsAsync(Columns, new { role, operation }));
            _snapshot.Add("permission update to U: neighbour", await db.ReadRowsAsync(Columns, new { role = keys[1].Role, operation = keys[1].Operation }));
            await Outcome("permission update with the old row version", () => queries.UpdatePermissionAsync(role, operation, "V", version, userId));
            _snapshot.Add("permission update with the old row version: row", await db.ReadRowsAsync(Columns, new { role, operation }));
            version = await PermissionVersionAsync(db, role, operation);
            await Outcome("permission update to lower case v", () => queries.UpdatePermissionAsync(role, operation, "v", version, userId + 1));
            _snapshot.Add("permission update to lower case v: row", await db.ReadRowsAsync(Columns, new { role, operation }));
            version = await PermissionVersionAsync(db, role, operation);
            await Outcome("permission update past the length", () => queries.UpdatePermissionAsync(role, operation, "NU", version, userId));
            _snapshot.Add("permission update past the length: row", await db.ReadRowsAsync(Columns, new { role, operation }));
            version = await PermissionVersionAsync(db, role, operation);
            await Outcome("permission update of an unknown role", () => queries.UpdatePermissionAsync(32000, operation, "U", version, userId));
            await Outcome("permission update of an unknown operation", () => queries.UpdatePermissionAsync(role, int.MaxValue, "U", version, userId));
        });
    }

    // ---- Employees of a role ----

    private async Task RoleEmployees()
    {
        var userId = await UserIdAsync();

        await Scenario("role employee add and remove", async (db, queries) =>
        {
            var role = (await db.QueryAsync<int>("SELECT TOP (1) CAST([role_id] AS int) FROM [dbo].[role_emp] GROUP BY [role_id] ORDER BY COUNT(*), [role_id];")).Single();
            var active = (await db.QueryAsync<int>(
                "SELECT TOP (1) e.[emp_id] FROM [dbo].[employee] e WHERE e.[active_ind] = 'Y' AND NOT EXISTS (SELECT 1 FROM [dbo].[role_emp] r WHERE r.[role_id] = @role AND r.[emp_id] = e.[emp_id]) ORDER BY e.[emp_id];",
                new { role })).Single();
            var inactive = (await db.QueryAsync<int>(
                "SELECT TOP (1) e.[emp_id] FROM [dbo].[employee] e WHERE e.[active_ind] <> 'Y' AND NOT EXISTS (SELECT 1 FROM [dbo].[role_emp] r WHERE r.[role_id] = @role AND r.[emp_id] = e.[emp_id]) ORDER BY e.[emp_id];",
                new { role })).Single();
            var member = (await db.QueryAsync<int>("SELECT TOP (1) [emp_id] FROM [dbo].[role_emp] WHERE [role_id] = @role ORDER BY [emp_id];", new { role })).Single();
            const string Columns = "SELECT [role_id], [emp_id], [last_update_userid], [last_update_dt], [curr_timestamp] FROM [dbo].[role_emp] WHERE [role_id] = @role ORDER BY [emp_id];";

            await Outcome("role employee add", () => queries.AddEmployeeRoleAsync(role, active, userId));
            await Outcome("role employee add of an inactive employee", () => queries.AddEmployeeRoleAsync(role, inactive, userId));
            await Outcome("role employee add of a member", () => queries.AddEmployeeRoleAsync(role, member, userId));
            _snapshot.Add("role employee add: rows", await db.ReadRowsAsync(Columns, new { role }));
            await Outcome("role employee remove", () => queries.RemoveEmployeeRoleAsync(role, member));
            await Outcome("role employee remove again", () => queries.RemoveEmployeeRoleAsync(role, member));
            await Outcome("role employee remove of a non member", () => queries.RemoveEmployeeRoleAsync(role, 0));
            _snapshot.Add("role employee remove: rows", await db.ReadRowsAsync(Columns, new { role }));
        });

        await Scenario("role employee add of an unknown employee", async (db, queries) =>
        {
            var role = (await db.QueryAsync<int>("SELECT TOP (1) CAST([role_id] AS int) FROM [dbo].[role] ORDER BY [role_id];")).Single();
            await Outcome("role employee add unknown employee", () => queries.AddEmployeeRoleAsync(role, -1, userId));
        });

        await Scenario("role employee add to an unknown role", async (db, queries) =>
        {
            var employee = (await db.QueryAsync<int>("SELECT TOP (1) [emp_id] FROM [dbo].[employee] WHERE [active_ind] = 'Y' ORDER BY [emp_id];")).Single();
            await Outcome("role employee add unknown role", () => queries.AddEmployeeRoleAsync(32000, employee, userId));
        });
    }

    // ---- Helpers ----

    private static async Task Scenario(string name, Func<LocalDatabase, SecurityQueries, Task> body)
    {
        await using var db = await LocalDatabase.OpenAsync();
        await body(db, new SecurityQueries(db.Dapper, db.Context));
    }

    /// <summary>The outcome of a write: its result, or the exception type and message with the SQL error number inside it.</summary>
    private async Task Outcome<T>(string scenario, Func<Task<T>> write)
    {
        try
        {
            _snapshot.Add(scenario, new { Result = await write() });
        }
        catch (Exception exception)
        {
            var sql = exception as SqlException ?? exception.InnerException as SqlException ?? exception.InnerException?.InnerException as SqlException;
            _snapshot.Add(scenario, new { Exception = exception.GetType().Name, exception.Message, SqlError = sql?.Number });
        }
    }

    private Task Outcome(string scenario, Func<Task> write) => Outcome(scenario, async () =>
    {
        await write();
        return "done";
    });

    private async Task ReadMenuAsync(LocalDatabase db, string scenario, int id)
    {
        _snapshot.Add(scenario + ": menu", await db.ReadRowsAsync(MenuColumns + "WHERE [menu_id] = @id;", new { id }));
        _snapshot.Add(scenario + ": operations", await db.ReadRowsAsync(OperationColumns + "WHERE [menu_id] = @id ORDER BY [oper_name];", new { id }));
        _snapshot.Add(scenario + ": permissions", await db.ReadRowsAsync(
            "SELECT o.[oper_name], p.[role_id], p.[permission_ind], p.[last_update_userid], p.[last_update_dt] FROM [dbo].[role_oper_perm] p " +
            "INNER JOIN [dbo].[operation] o ON o.[oper_id] = p.[oper_id] WHERE o.[menu_id] = @id ORDER BY o.[oper_name], p.[role_id];", new { id }));
    }

    private async Task ReadOperationAsync(LocalDatabase db, string scenario, int id)
    {
        _snapshot.Add(scenario + ": operation", await db.ReadRowsAsync(OperationColumns + "WHERE [oper_id] = @id;", new { id }));
        _snapshot.Add(scenario + ": operation menu", await db.ReadRowsAsync("SELECT [menu_id] FROM [dbo].[operation] WHERE [oper_id] = @id;", new { id }));
        _snapshot.Add(scenario + ": permissions", await db.ReadRowsAsync(
            "SELECT [role_id], [permission_ind], [last_update_userid], [last_update_dt] FROM [dbo].[role_oper_perm] WHERE [oper_id] = @id ORDER BY [role_id];", new { id }));
    }

    private static async Task<int> UserIdAsync()
    {
        await using var db = await LocalDatabase.OpenAsync();
        return (await db.QueryAsync<int>("SELECT TOP (1) [emp_id] FROM [dbo].[employee] WHERE [active_ind] = 'Y' ORDER BY [emp_id];")).Single();
    }

    private static async Task<byte[]> RowVersionAsync(LocalDatabase db, string table, string keyColumn, int key) =>
        (await db.QueryAsync<byte[]>($"SELECT [curr_timestamp] FROM [dbo].[{table}] WHERE [{keyColumn}] = @key;", new { key })).Single();

    private static async Task<byte[]> PermissionVersionAsync(LocalDatabase db, int role, int operation) =>
        (await db.QueryAsync<byte[]>("SELECT [curr_timestamp] FROM [dbo].[role_oper_perm] WHERE [role_id] = @role AND [oper_id] = @operation;", new { role, operation })).Single();

    private static async Task<string> AbsentRoleNameAsync(LocalDatabase db, string name)
    {
        Assert.Empty(await db.QueryAsync<int>("SELECT 1 FROM [dbo].[role] WHERE [role_name] LIKE @prefix;", new { prefix = name + "%" }));
        return name;
    }

    /// <summary>A name used by no menu and no operation (a menu insert also adds an operation of the same name).</summary>
    private static async Task<string> AbsentNameAsync(LocalDatabase db, string name)
    {
        Assert.Empty(await db.QueryAsync<int>(
            "SELECT 1 FROM [dbo].[menu] WHERE [menu_name] LIKE @prefix UNION ALL SELECT 1 FROM [dbo].[operation] WHERE [oper_name] LIKE @prefix;", new { prefix = name + "%" }));
        return name;
    }
}
