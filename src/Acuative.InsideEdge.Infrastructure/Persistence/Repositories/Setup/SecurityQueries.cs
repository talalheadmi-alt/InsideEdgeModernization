using System.Data;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;

/// <summary>
/// Parameterized SQL of the Maintain > System > Security screens over the legacy tables role, menu, operation,
/// role_oper_perm and role_emp (shared with the running WinForms application; no schema change). Menu and operation
/// writes call the legacy usp_security_i_u_menu_operation so the rows look like the WinForms ones; the role and
/// permission statements are the legacy RoleComponent / usp_u_assign_permission / usp_employee_role statements,
/// parameterized and matching curr_timestamp where the row has one.
/// </summary>
public sealed class SecurityQueries(IDapperContext dapper) : ISecurityQueries, ISecurityStore
{
    private const string UserName =
        "(SELECT CONVERT(varchar(11), u.[emp_id]) + ' - ' + RTRIM(u.[emp_last_name]) + ', ' + RTRIM(u.[emp_first_name]) FROM [dbo].[employee] u WHERE u.[emp_id] = {0}.[last_update_userid])";

    private const string RoleSelect =
        "SELECT CAST(r.[role_id] AS int) AS RoleId, RTRIM(r.[role_name]) AS RoleName, r.[role_desc] AS RoleDesc, r.[comments] AS Comments, " +
        "r.[active_ind] AS ActiveInd, r.[last_update_userid] AS LastUpdateUserId, r.[last_update_dt] AS LastUpdateDt, " +
        "{0} AS LastUpdateUserName, r.[curr_timestamp] AS RowVersion, " +
        "(SELECT COUNT(*) FROM [dbo].[role_emp] re WHERE re.[role_id] = r.[role_id]) AS EmployeeCount FROM [dbo].[role] r ";

    private const string MenuSelect =
        "SELECT CAST(m.[menu_id] AS int) AS MenuId, RTRIM(m.[menu_name]) AS MenuName, m.[menu_desc] AS MenuDesc, RTRIM(m.[display_menu_name]) AS DisplayMenuName, " +
        "CAST(m.[parent_menu_id] AS int) AS ParentMenuId, RTRIM(p.[menu_name]) AS ParentMenuName, m.[active_ind] AS ActiveInd, m.[display_ind] AS DisplayInd, " +
        "m.[last_update_userid] AS LastUpdateUserId, m.[last_update_dt] AS LastUpdateDt, {0} AS LastUpdateUserName, m.[curr_timestamp] AS RowVersion, " +
        "(SELECT COUNT(*) FROM [dbo].[menu] c WHERE c.[parent_menu_id] = m.[menu_id] AND c.[menu_id] <> m.[menu_id]) AS ChildCount " +
        "FROM [dbo].[menu] m LEFT JOIN [dbo].[menu] p ON p.[menu_id] = m.[parent_menu_id] ";

    private const string OperationSelect =
        "SELECT o.[oper_id] AS OperId, CAST(o.[menu_id] AS int) AS MenuId, RTRIM(m.[menu_name]) AS MenuName, RTRIM(o.[oper_name]) AS OperName, " +
        "ISNULL(o.[active_ind], 'N') AS ActiveInd, o.[last_update_userid] AS LastUpdateUserId, o.[last_update_dt] AS LastUpdateDt, {0} AS LastUpdateUserName, " +
        "o.[curr_timestamp] AS RowVersion, CAST(CASE WHEN o.[oper_name] = m.[menu_name] THEN 1 ELSE 0 END AS bit) AS IsMenuOperation " +
        "FROM [dbo].[operation] o INNER JOIN [dbo].[menu] m ON m.[menu_id] = o.[menu_id] ";

    private const string EmployeeColumns =
        "SELECT DISTINCT e.[emp_id] AS EmployeeId, RTRIM(e.[emp_first_name]) AS FirstName, RTRIM(e.[emp_last_name]) AS LastName, " +
        "RTRIM(t.[emp_type_cd]) AS EmployeeTypeCode, RTRIM(e.[emp_title_cd]) AS EmployeeTitleCode, e.[active_ind] AS ActiveIndicator " +
        "FROM [dbo].[employee] e LEFT JOIN [dbo].[emp_emp_type] t ON t.[emp_id] = e.[emp_id] ";

    private const string MenuOperationProcedure = "dbo.usp_security_i_u_menu_operation";

    // ---- Roles ----

    public Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<RoleDto>(string.Format(RoleSelect, string.Format(UserName, "r")) + "ORDER BY r.[role_name];", ct: ct);

    public async Task<RoleDto?> FindRoleAsync(int roleId, CancellationToken ct = default) =>
        (await dapper.QueryAsync<RoleDto>(string.Format(RoleSelect, string.Format(UserName, "r")) + "WHERE r.[role_id] = @roleId;", new { roleId }, ct: ct)).FirstOrDefault();

    public async Task<bool> RoleNameExistsAsync(string roleName, int? excludeRoleId, CancellationToken ct = default) =>
        await dapper.ExecuteScalarAsync<int>(
            "SELECT CASE WHEN EXISTS (SELECT 1 FROM [dbo].[role] WHERE [role_name] = @name AND (@exclude IS NULL OR [role_id] <> @exclude)) THEN 1 ELSE 0 END;",
            new { name = Ansi(roleName, 50), exclude = excludeRoleId },
            ct: ct) == 1;

    public Task<IReadOnlyList<RoleOption>> GetRoleOptionsAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<RoleOption>(
            "SELECT CAST([role_id] AS int) AS RoleId, RTRIM([role_name]) AS RoleName, [role_desc] AS RoleDesc, [active_ind] AS ActiveInd FROM [dbo].[role] ORDER BY [role_name];",
            ct: ct);

    public Task<int> InsertRoleAsync(RoleValues values, int userId, CancellationToken ct = default) =>
        Translate(async () => (await dapper.QueryAsync<int>(
            "DECLARE @role_id int; " +
            "INSERT INTO [dbo].[role] ([role_name], [role_desc], [active_ind], [comments], [last_update_userid], [last_update_dt]) " +
            "VALUES (@name, @description, @active, @comments, @userId, GETDATE()); " +
            "SET @role_id = SCOPE_IDENTITY(); " +
            "INSERT INTO [dbo].[role_oper_perm] ([role_id], [oper_id], [permission_ind], [last_update_userid], [last_update_dt]) " +
            "SELECT @role_id, [oper_id], 'N', @userId, GETDATE() FROM [dbo].[operation]; " +
            "SELECT @role_id;",
            RoleParameters(values, userId),
            ct: ct)).Single());

    public Task UpdateRoleAsync(int roleId, RoleValues values, byte[] rowVersion, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var parameters = new DynamicParameters(RoleParameters(values, userId));
            parameters.Add("roleId", roleId);
            parameters.Add("rowVersion", rowVersion, DbType.Binary, size: 8);
            var updated = await dapper.ExecuteAsync(
                "UPDATE [dbo].[role] SET [role_name] = @name, [role_desc] = @description, [active_ind] = @active, [comments] = @comments, " +
                "[last_update_userid] = @userId, [last_update_dt] = GETDATE() WHERE [role_id] = @roleId AND [curr_timestamp] = @rowVersion;",
                parameters,
                ct: ct);
            return updated > 0 ? updated : throw new ConcurrencyConflictException("The role was changed or deleted since it was read.");
        });

    public Task<bool> DeleteRoleAsync(int roleId, CancellationToken ct = default) =>
        Translate(async () => await dapper.ExecuteScalarAsync<int>(
            "DELETE FROM [dbo].[role_oper_perm] WHERE [role_id] = @roleId; " +
            "DELETE FROM [dbo].[role_emp] WHERE [role_id] = @roleId; " +
            "DELETE FROM [dbo].[role] WHERE [role_id] = @roleId; " +
            "SELECT @@ROWCOUNT;",
            new { roleId },
            ct: ct) > 0);

    // ---- Menus ----

    public Task<IReadOnlyList<MenuMasterDto>> GetMenusAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<MenuMasterDto>(string.Format(MenuSelect, string.Format(UserName, "m")) + "ORDER BY m.[menu_name];", ct: ct);

    public async Task<MenuMasterDto?> FindMenuAsync(int menuId, CancellationToken ct = default) =>
        (await dapper.QueryAsync<MenuMasterDto>(string.Format(MenuSelect, string.Format(UserName, "m")) + "WHERE m.[menu_id] = @menuId;", new { menuId }, ct: ct)).FirstOrDefault();

    public Task<IReadOnlyList<MenuOption>> GetMenuOptionsAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<MenuOption>(
            "SELECT CAST([menu_id] AS int) AS MenuId, RTRIM(ISNULL([menu_name], '--')) AS MenuName, CAST([parent_menu_id] AS int) AS ParentMenuId FROM [dbo].[menu] ORDER BY [menu_name];",
            ct: ct);

    public async Task<bool> MenuNameExistsAsync(string menuName, int? excludeMenuId, CancellationToken ct = default) =>
        await dapper.ExecuteScalarAsync<int>(
            "SELECT CASE WHEN EXISTS (SELECT 1 FROM [dbo].[menu] WHERE [menu_name] = @name AND (@exclude IS NULL OR [menu_id] <> @exclude)) THEN 1 ELSE 0 END;",
            new { name = Ansi(menuName, 50), exclude = excludeMenuId },
            ct: ct) == 1;

    public Task<int> InsertMenuAsync(MenuValues values, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            await dapper.ExecuteAsync(MenuOperationProcedure, MenuParameters(0, values, userId, null, "I"), CommandType.StoredProcedure, ct);
            return await dapper.ExecuteScalarAsync<int>(
                "SELECT CAST([menu_id] AS int) FROM [dbo].[menu] WHERE [menu_name] = @name;", new { name = Ansi(values.MenuName, 50) }, ct: ct);
        });

    public Task UpdateMenuAsync(int menuId, MenuValues values, byte[] rowVersion, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            await LockVersionAsync("menu", "menu_id", menuId, rowVersion, ct);
            return await dapper.ExecuteAsync(MenuOperationProcedure, MenuParameters(menuId, values, userId, rowVersion, "U"), CommandType.StoredProcedure, ct);
        });

    public Task DeleteMenuAsync(int menuId, int userId, CancellationToken ct = default) =>
        Translate(() => dapper.ExecuteAsync(
            MenuOperationProcedure,
            MenuParameters(menuId, new MenuValues(string.Empty, null, string.Empty, null, "Y", "Y"), userId, null, "D"),
            CommandType.StoredProcedure,
            ct));

    // ---- Operations ----

    public Task<IReadOnlyList<OperationDto>> GetOperationsAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<OperationDto>(string.Format(OperationSelect, string.Format(UserName, "o")) + "ORDER BY m.[menu_name], o.[oper_name];", ct: ct);

    public async Task<OperationDto?> FindOperationAsync(int operId, CancellationToken ct = default) =>
        (await dapper.QueryAsync<OperationDto>(string.Format(OperationSelect, string.Format(UserName, "o")) + "WHERE o.[oper_id] = @operId;", new { operId }, ct: ct)).FirstOrDefault();

    public async Task<bool> OperationNameExistsAsync(string operName, int? excludeOperId, CancellationToken ct = default) =>
        await dapper.ExecuteScalarAsync<int>(
            "SELECT CASE WHEN EXISTS (SELECT 1 FROM [dbo].[operation] WHERE [oper_name] = @name AND (@exclude IS NULL OR [oper_id] <> @exclude)) THEN 1 ELSE 0 END;",
            new { name = Ansi(operName, 50), exclude = excludeOperId },
            ct: ct) == 1;

    public Task<int> InsertOperationAsync(OperationValues values, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            await dapper.ExecuteAsync(MenuOperationProcedure, OperationParameters(0, values, userId, null, "I"), CommandType.StoredProcedure, ct);
            return await dapper.ExecuteScalarAsync<int>(
                "SELECT [oper_id] FROM [dbo].[operation] WHERE [oper_name] = @name;", new { name = Ansi(values.OperName, 50) }, ct: ct);
        });

    public Task UpdateOperationAsync(int operId, OperationValues values, byte[] rowVersion, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            await LockVersionAsync("operation", "oper_id", operId, rowVersion, ct);
            return await dapper.ExecuteAsync(MenuOperationProcedure, OperationParameters(operId, values, userId, rowVersion, "U"), CommandType.StoredProcedure, ct);
        });

    public Task DeleteOperationAsync(int operId, int userId, CancellationToken ct = default) =>
        Translate(() => dapper.ExecuteAsync(
            MenuOperationProcedure,
            OperationParameters(operId, new OperationValues(0, string.Empty, "Y"), userId, null, "D"),
            CommandType.StoredProcedure,
            ct));

    // ---- Role permissions ----

    public Task<IReadOnlyList<RolePermissionRow>> GetRolePermissionsAsync(int roleId, CancellationToken ct = default) =>
        dapper.QueryAsync<RolePermissionRow>(
            "SELECT p.[oper_id] AS OperId, CAST(o.[menu_id] AS int) AS MenuId, RTRIM(m.[menu_name]) AS MenuName, RTRIM(m.[display_menu_name]) AS DisplayMenuName, " +
            "CAST(m.[parent_menu_id] AS int) AS ParentMenuId, RTRIM(o.[oper_name]) AS OperName, RTRIM(p.[permission_ind]) AS Permission, p.[curr_timestamp] AS RowVersion " +
            "FROM [dbo].[role_oper_perm] p INNER JOIN [dbo].[operation] o ON o.[oper_id] = p.[oper_id] INNER JOIN [dbo].[menu] m ON m.[menu_id] = o.[menu_id] " +
            "WHERE p.[role_id] = @roleId ORDER BY m.[menu_name], o.[oper_name];",
            new { roleId },
            ct: ct);

    public Task UpdatePermissionAsync(int roleId, int operId, string permission, byte[] rowVersion, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var parameters = new DynamicParameters();
            parameters.Add("roleId", roleId);
            parameters.Add("operId", operId);
            parameters.Add("permission", Ansi(permission, 1));
            parameters.Add("userId", userId);
            parameters.Add("rowVersion", rowVersion, DbType.Binary, size: 8);
            var updated = await dapper.ExecuteAsync(
                "UPDATE [dbo].[role_oper_perm] SET [permission_ind] = @permission, [last_update_userid] = @userId, [last_update_dt] = GETDATE() " +
                "WHERE [role_id] = @roleId AND [oper_id] = @operId AND [curr_timestamp] = @rowVersion;",
                parameters,
                ct: ct);
            return updated > 0 ? updated : throw new ConcurrencyConflictException("The permission was changed since it was read.");
        });

    // ---- Employees of a role ----

    public Task<IReadOnlyList<RoleEmployeeDto>> GetRoleMembersAsync(int roleId, CancellationToken ct = default) =>
        dapper.QueryAsync<RoleEmployeeDto>(
            EmployeeColumns + "INNER JOIN [dbo].[role_emp] re ON re.[emp_id] = e.[emp_id] WHERE re.[role_id] = @roleId ORDER BY LastName, FirstName, EmployeeId;",
            new { roleId },
            ct: ct);

    public Task<IReadOnlyList<RoleEmployeeDto>> GetRoleCandidatesAsync(int roleId, string? filterBy, string? code, CancellationToken ct = default) =>
        dapper.QueryAsync<RoleEmployeeDto>(
            EmployeeColumns +
            "WHERE e.[active_ind] = 'Y' AND NOT EXISTS (SELECT 1 FROM [dbo].[role_emp] re WHERE re.[role_id] = @roleId AND re.[emp_id] = e.[emp_id]) " +
            "AND (@filterBy IS NULL OR (@filterBy = 'type' AND t.[emp_type_cd] = @code) OR (@filterBy = 'title' AND e.[emp_title_cd] = @code)) " +
            "ORDER BY LastName, FirstName, EmployeeId;",
            new { roleId, filterBy = Ansi(filterBy, 5), code = Ansi(code, 5) },
            ct: ct);

    public Task<IReadOnlyList<EmployeeTitleOption>> GetEmployeeTitlesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<EmployeeTitleOption>(
            "SELECT RTRIM([emp_title_cd]) AS Code, RTRIM([emp_title_desc]) AS Description FROM [dbo].[emp_title] ORDER BY [emp_title_desc];",
            ct: ct);

    public Task<IReadOnlyList<int>> GetActiveEmployeeIdsAsync(IReadOnlyCollection<int> employeeIds, CancellationToken ct = default) =>
        dapper.QueryAsync<int>("SELECT [emp_id] FROM [dbo].[employee] WHERE [active_ind] = 'Y' AND [emp_id] IN @ids;", new { ids = employeeIds.ToArray() }, ct: ct);

    public async Task<EmployeeNameDto?> FindEmployeeAsync(int employeeId, CancellationToken ct = default) =>
        (await dapper.QueryAsync<EmployeeNameDto>(
            "SELECT [emp_id] AS EmployeeId, RTRIM([emp_last_name]) + ', ' + RTRIM([emp_first_name]) AS EmployeeName, [active_ind] AS ActiveIndicator " +
            "FROM [dbo].[employee] WHERE [emp_id] = @employeeId;",
            new { employeeId },
            ct: ct)).FirstOrDefault();

    public Task<IReadOnlyList<RoleOption>> GetEmployeeRolesAsync(int employeeId, CancellationToken ct = default) =>
        dapper.QueryAsync<RoleOption>(
            "SELECT DISTINCT CAST(r.[role_id] AS int) AS RoleId, RTRIM(r.[role_name]) AS RoleName, r.[role_desc] AS RoleDesc, r.[active_ind] AS ActiveInd " +
            "FROM [dbo].[role_emp] re INNER JOIN [dbo].[role] r ON r.[role_id] = re.[role_id] WHERE re.[emp_id] = @employeeId ORDER BY RoleName;",
            new { employeeId },
            ct: ct);

    public Task<IReadOnlyList<RoleMenuNodeDto>> GetRoleMenuTreeAsync(int roleId, CancellationToken ct = default) =>
        dapper.QueryAsync<RoleMenuNodeDto>(
            "SELECT CAST(m.[menu_id] AS int) AS MenuId, CAST(m.[parent_menu_id] AS int) AS ParentMenuId, RTRIM(m.[menu_name]) AS MenuName, " +
            "RTRIM(m.[display_menu_name]) AS DisplayMenuName, RTRIM(p.[permission_ind]) AS Permission " +
            "FROM [dbo].[role_oper_perm] p INNER JOIN [dbo].[operation] o ON o.[oper_id] = p.[oper_id] " +
            "INNER JOIN [dbo].[menu] m ON m.[menu_id] = o.[menu_id] AND o.[oper_name] = m.[menu_name] " +
            "WHERE p.[role_id] = @roleId ORDER BY m.[menu_name];",
            new { roleId },
            ct: ct);

    public Task<IReadOnlyList<int>> GetRoleEmployeeIdsAsync(int roleId, CancellationToken ct = default) =>
        dapper.QueryAsync<int>("SELECT [emp_id] FROM [dbo].[role_emp] WHERE [role_id] = @roleId;", new { roleId }, ct: ct);

    public Task<bool> AddEmployeeRoleAsync(int roleId, int employeeId, int userId, CancellationToken ct = default) =>
        Translate(async () => await dapper.ExecuteAsync(
            "INSERT INTO [dbo].[role_emp] ([role_id], [emp_id], [last_update_userid], [last_update_dt]) " +
            "SELECT @roleId, @employeeId, @userId, GETDATE() " +
            "WHERE NOT EXISTS (SELECT 1 FROM [dbo].[role_emp] WITH (UPDLOCK, HOLDLOCK) WHERE [role_id] = @roleId AND [emp_id] = @employeeId);",
            new { roleId, employeeId, userId },
            ct: ct) > 0);

    public Task<bool> RemoveEmployeeRoleAsync(int roleId, int employeeId, CancellationToken ct = default) =>
        Translate(async () => await dapper.ExecuteAsync(
            "DELETE FROM [dbo].[role_emp] WHERE [role_id] = @roleId AND [emp_id] = @employeeId;",
            new { roleId, employeeId },
            ct: ct) > 0);

    public async Task<string> GetFormPermissionAsync(int employeeId, string menuName, CancellationToken ct = default)
    {
        var rank = await dapper.ExecuteScalarAsync<int>(
            "SELECT ISNULL(MIN(CASE p.[permission_ind] WHEN 'U' THEN 0 WHEN 'V' THEN 1 ELSE 2 END), 2) " +
            "FROM [dbo].[role_emp] re INNER JOIN [dbo].[role_oper_perm] p ON p.[role_id] = re.[role_id] " +
            "INNER JOIN [dbo].[operation] o ON o.[oper_id] = p.[oper_id] INNER JOIN [dbo].[menu] m ON m.[menu_id] = o.[menu_id] " +
            "WHERE re.[emp_id] = @employeeId AND m.[menu_name] = @menu AND o.[oper_name] = @menu;",
            new { employeeId, menu = Ansi(menuName, 50) },
            ct: ct);
        return rank switch { 0 => "U", 1 => "V", _ => "N" };
    }

    // ---- Helpers ----

    /// <summary>Locks the row and checks that it still has the version the user read (the procedure's own check is not reliable: RAISERROR 50010 has no sys.messages row).</summary>
    private async Task LockVersionAsync(string table, string keyColumn, int key, byte[] rowVersion, CancellationToken ct)
    {
        var parameters = new DynamicParameters();
        parameters.Add("key", key);
        parameters.Add("rowVersion", rowVersion, DbType.Binary, size: 8);
        var found = await dapper.ExecuteScalarAsync<int>(
            $"SELECT COUNT(*) FROM [dbo].[{table}] WITH (UPDLOCK, HOLDLOCK) WHERE [{keyColumn}] = @key AND [curr_timestamp] = @rowVersion;",
            parameters,
            ct: ct);
        if (found == 0)
        {
            throw new ConcurrencyConflictException($"The {table} row was changed or deleted since it was read.");
        }
    }

    private static object RoleParameters(RoleValues values, int userId) => new
    {
        name = Ansi(values.RoleName, 50),
        description = Ansi(values.RoleDesc, 100),
        active = Ansi(values.ActiveInd, 1),
        comments = Ansi(values.Comments, 1000),
        userId
    };

    private static DynamicParameters MenuParameters(int menuId, MenuValues values, int userId, byte[]? rowVersion, string mode)
    {
        var parameters = new DynamicParameters();
        parameters.Add("menu_id", (short)menuId, DbType.Int16);
        parameters.Add("menu_name", Ansi(values.MenuName, 50));
        parameters.Add("menu_desc", Ansi(values.MenuDesc, 100));
        parameters.Add("display_menu_name", Ansi(values.DisplayMenuName, 50));
        parameters.Add("parent_menu_id", values.ParentMenuId is { } parent ? (short?)parent : null, DbType.Int16);
        parameters.Add("display_ind", Ansi(values.DisplayInd, 1));
        parameters.Add("active_ind", Ansi(values.ActiveInd, 1));
        parameters.Add("oper_id", 0);
        parameters.Add("oper_name", Ansi(string.Empty, 50));
        parameters.Add("last_update_userid", userId);
        parameters.Add("curr_timestamp", rowVersion, DbType.Binary, size: 8);
        parameters.Add("mode", Ansi(mode, 1));
        parameters.Add("table_type", Ansi("M", 1));
        return parameters;
    }

    private static DynamicParameters OperationParameters(int operId, OperationValues values, int userId, byte[]? rowVersion, string mode)
    {
        var parameters = new DynamicParameters();
        parameters.Add("menu_id", (short)values.MenuId, DbType.Int16);
        parameters.Add("menu_name", Ansi(string.Empty, 50));
        parameters.Add("menu_desc", Ansi(null, 100));
        parameters.Add("display_menu_name", Ansi(string.Empty, 50));
        parameters.Add("parent_menu_id", (short)0, DbType.Int16);
        parameters.Add("display_ind", Ansi("Y", 1));
        parameters.Add("active_ind", Ansi(values.ActiveInd, 1));
        parameters.Add("oper_id", operId);
        parameters.Add("oper_name", Ansi(values.OperName, 50));
        parameters.Add("last_update_userid", userId);
        parameters.Add("curr_timestamp", rowVersion, DbType.Binary, size: 8);
        parameters.Add("mode", Ansi(mode, 1));
        parameters.Add("table_type", Ansi("O", 1));
        return parameters;
    }

    private static DbString Ansi(string? value, int length) => new() { Value = value, IsAnsi = true, Length = length };

    /// <summary>
    /// SQL errors as the application's exceptions. usp_handle_exception re-raises a procedure's error as "2601: ..." with
    /// error number 50000, so the original number is read from the message too.
    /// </summary>
    private static async Task<T> Translate<T>(Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (SqlException ex) when (Is(ex, 2601, 2627) || ex.Message.Contains("ndx_", StringComparison.OrdinalIgnoreCase))
        {
            throw new DuplicateKeyException("A row with the same name already exists.", ex);
        }
        catch (SqlException ex) when (Is(ex, 547))
        {
            throw new ReferenceConstraintException("A foreign key rejected the change.", ex);
        }
        catch (SqlException ex) when (ex.Message.Contains("50010", StringComparison.Ordinal))
        {
            throw new ConcurrencyConflictException("The row was changed since it was read.", ex);
        }
    }

    private static bool Is(SqlException exception, params int[] numbers) =>
        numbers.Contains(exception.Number)
        || numbers.Any(n => exception.Message.StartsWith(n.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":", StringComparison.Ordinal));
}
