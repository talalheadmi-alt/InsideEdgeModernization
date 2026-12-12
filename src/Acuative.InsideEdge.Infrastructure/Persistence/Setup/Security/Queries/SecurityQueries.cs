using System.Data;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Security.Contracts;
using Acuative.InsideEdge.Application.Setup.Security.Persistence;
using Acuative.InsideEdge.Domain.Setup.Employees;
using Acuative.InsideEdge.Domain.Setup.Geography;
using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Acuative.InsideEdge.SharedKernel.Paging;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Security.Queries;

/// <summary>
/// Queries of the Maintain > System > Security screens over the legacy tables role, menu, operation, role_oper_perm
/// and role_emp (shared with the running WinForms application; no schema change). Reads and role/permission writes are
/// LINQ on the tables EF maps; menu and operation writes call the legacy usp_security_i_u_menu_operation so the rows
/// look like the WinForms ones. Text values are cut to the column length first, as the fixed-length varchar parameters
/// of the legacy statements did.
/// </summary>
public sealed class SecurityQueries(IDapperContext dapper, AppDbContext context) : ISecurityQueries, ISecurityStore
{
    private const string MenuOperationProcedure = "dbo.usp_security_i_u_menu_operation";

    // ---- Roles ----

    public async Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken ct = default) =>
        await SelectRoles(context.Set<Role>().OrderBy(r => r.RoleName)).ToListAsync(ct);

    public Task<PagedResult<RoleDto>> GetRolePageAsync(string? search, int page, int pageSize, CancellationToken ct = default)
    {
        IQueryable<Role> roles = context.Set<Role>();
        if (search is not null)
        {
            var id = IdOf(search, short.MaxValue);
            roles = roles.Where(r => r.RoleId == id || r.RoleName.Contains(search) || (r.RoleDescription != null && r.RoleDescription.Contains(search)));
        }

        return PageAsync(SelectRoles(roles.OrderBy(r => r.RoleName).ThenBy(r => r.RoleId)), page, pageSize, ct);
    }

    public Task<RoleDto?> FindRoleAsync(int roleId, CancellationToken ct = default) =>
        SelectRoles(context.Set<Role>().Where(r => r.RoleId == SmallintKey(roleId))).FirstOrDefaultAsync(ct);

    public Task<bool> RoleNameExistsAsync(string roleName, int? excludeRoleId, CancellationToken ct = default)
    {
        var name = Cut(roleName, 50);
        return context.Set<Role>().AnyAsync(r => r.RoleName == name && (SmallintKey(excludeRoleId) == null || r.RoleId != SmallintKey(excludeRoleId)), ct);
    }

    public async Task<IReadOnlyList<RoleOption>> GetRoleOptionsAsync(CancellationToken ct = default) =>
        await context.Set<Role>()
            .OrderBy(r => r.RoleName)
            .Select(r => new RoleOption { RoleId = r.RoleId, RoleName = r.RoleName.TrimEnd(), RoleDesc = r.RoleDescription, ActiveInd = r.ActiveIndicator })
            .ToListAsync(ct);

    /// <summary>The role, then a permission row 'N' for every operation, both stamped with the database time.</summary>
    public Task<int> InsertRoleAsync(RoleValues values, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var now = await DatabaseNowAsync(ct);
            var role = new Role
            {
                RoleName = Cut(values.RoleName, 50)!,
                RoleDescription = Cut(values.RoleDesc, 100),
                ActiveIndicator = Cut(values.ActiveInd, 1)!,
                Comments = Cut(values.Comments, 1000),
                LastUpdateUserId = userId,
                LastUpdateDateTime = now
            };
            await SaveAddedAsync([role], ct);

            var operationIds = await context.Set<Operation>().Select(o => o.OperationId).ToListAsync(ct);
            await SaveAddedAsync(
                operationIds.Select(operationId => new RoleOperationPermission
                {
                    RoleId = role.RoleId,
                    OperationId = operationId,
                    PermissionInd = "N",
                    LastUpdateUserId = userId,
                    LastUpdateDateTime = now
                }).ToList(),
                ct);
            return (int)role.RoleId;
        });

    public Task UpdateRoleAsync(int roleId, RoleValues values, byte[] rowVersion, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var name = Cut(values.RoleName, 50)!;
            var description = Cut(values.RoleDesc, 100);
            var active = Cut(values.ActiveInd, 1)!;
            var comments = Cut(values.Comments, 1000);
            var updated = await context.Set<Role>()
                .Where(r => r.RoleId == SmallintKey(roleId) && r.RowVersion == rowVersion)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(r => r.RoleName, name)
                        .SetProperty(r => r.RoleDescription, description)
                        .SetProperty(r => r.ActiveIndicator, active)
                        .SetProperty(r => r.Comments, comments)
                        .SetProperty(r => r.LastUpdateUserId, userId)
                        .SetProperty(r => r.LastUpdateDateTime, _ => DateTime.Now),
                    ct);
            return updated > 0 ? updated : throw new ConcurrencyConflictException("The role was changed or deleted since it was read.");
        });

    public Task<bool> DeleteRoleAsync(int roleId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            await context.Set<RoleOperationPermission>().Where(p => p.RoleId == SmallintKey(roleId)).ExecuteDeleteAsync(ct);
            await context.Set<RoleEmployee>().Where(re => re.RoleId == SmallintKey(roleId)).ExecuteDeleteAsync(ct);
            return await context.Set<Role>().Where(r => r.RoleId == SmallintKey(roleId)).ExecuteDeleteAsync(ct) > 0;
        });

    // ---- Menus ----

    public async Task<IReadOnlyList<MenuMasterDto>> GetMenusAsync(CancellationToken ct = default) =>
        await SelectMenus(context.Set<Menu>().OrderBy(m => m.MenuName)).ToListAsync(ct);

    public Task<PagedResult<MenuMasterDto>> GetMenuPageAsync(string? search, int page, int pageSize, CancellationToken ct = default)
    {
        var menus = SelectMenus(context.Set<Menu>());
        if (search is not null)
        {
            var id = IdOf(search, short.MaxValue);
            menus = menus.Where(m => m.MenuId == id || m.MenuName.Contains(search) || m.DisplayMenuName.Contains(search)
                || (m.ParentMenuName != null && m.ParentMenuName.Contains(search)));
        }

        return PageAsync(menus.OrderBy(m => m.MenuName).ThenBy(m => m.MenuId), page, pageSize, ct);
    }

    public Task<MenuMasterDto?> FindMenuAsync(int menuId, CancellationToken ct = default) =>
        SelectMenus(context.Set<Menu>().Where(m => m.MenuId == SmallintKey(menuId))).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<MenuOption>> GetMenuOptionsAsync(CancellationToken ct = default) =>
        await context.Set<Menu>()
            .OrderBy(m => m.MenuName)
            .Select(m => new MenuOption { MenuId = m.MenuId, MenuName = m.MenuName.TrimEnd(), ParentMenuId = m.ParentMenuId })
            .ToListAsync(ct);

    public Task<bool> MenuNameExistsAsync(string menuName, int? excludeMenuId, CancellationToken ct = default)
    {
        var name = Cut(menuName, 50);
        return context.Set<Menu>().AnyAsync(m => m.MenuName == name && (SmallintKey(excludeMenuId) == null || m.MenuId != SmallintKey(excludeMenuId)), ct);
    }

    public Task<int> InsertMenuAsync(MenuValues values, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            await dapper.ExecuteAsync(MenuOperationProcedure, MenuParameters(0, values, userId, null, "I"), CommandType.StoredProcedure, ct);
            var name = Cut(values.MenuName, 50);
            return await context.Set<Menu>().Where(m => m.MenuName == name).Select(m => (int)m.MenuId).FirstOrDefaultAsync(ct);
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

    public async Task<IReadOnlyList<OperationDto>> GetOperationsAsync(CancellationToken ct = default) =>
        await SelectOperations(null).ToListAsync(ct);

    public Task<PagedResult<OperationDto>> GetOperationPageAsync(
        string? search, bool includeMenuOperations, int page, int pageSize, CancellationToken ct = default)
    {
        var operations = SelectOperations(null);
        if (!includeMenuOperations)
        {
            operations = operations.Where(o => !o.IsMenuOperation);
        }

        if (search is not null)
        {
            var id = IdOf(search, int.MaxValue);
            operations = operations.Where(o => o.OperId == id || o.OperName.Contains(search) || o.MenuName.Contains(search));
        }

        return PageAsync(operations.OrderBy(o => o.MenuName).ThenBy(o => o.OperName).ThenBy(o => o.OperId), page, pageSize, ct);
    }

    public Task<OperationDto?> FindOperationAsync(int operId, CancellationToken ct = default) =>
        SelectOperations(operId).FirstOrDefaultAsync(ct);

    public Task<bool> OperationNameExistsAsync(string operName, int? excludeOperId, CancellationToken ct = default)
    {
        var name = Cut(operName, 50);
        return context.Set<Operation>().AnyAsync(o => o.OperationName == name && (excludeOperId == null || o.OperationId != excludeOperId), ct);
    }

    public Task<int> InsertOperationAsync(OperationValues values, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            await dapper.ExecuteAsync(MenuOperationProcedure, OperationParameters(0, values, userId, null, "I"), CommandType.StoredProcedure, ct);
            var name = Cut(values.OperName, 50);
            return await context.Set<Operation>().Where(o => o.OperationName == name).Select(o => o.OperationId).FirstOrDefaultAsync(ct);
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

    public async Task<IReadOnlyList<RolePermissionRow>> GetRolePermissionsAsync(int roleId, CancellationToken ct = default) =>
        await (from p in context.Set<RoleOperationPermission>()
               join o in context.Set<Operation>() on p.OperationId equals o.OperationId
               join m in context.Set<Menu>() on o.MenuId equals (short?)m.MenuId
               where p.RoleId == SmallintKey(roleId)
               orderby m.MenuName, o.OperationName
               select new RolePermissionRow
               {
                   OperId = p.OperationId,
                   MenuId = (int)o.MenuId!,
                   MenuName = m.MenuName.TrimEnd(),
                   DisplayMenuName = m.DisplayMenuName.TrimEnd(),
                   ParentMenuId = m.ParentMenuId,
                   OperName = o.OperationName.TrimEnd(),
                   Permission = p.PermissionInd.TrimEnd(),
                   RowVersion = p.RowVersion
               }).ToListAsync(ct);

    public Task UpdatePermissionAsync(int roleId, int operId, string permission, byte[] rowVersion, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var value = Cut(permission, 1)!;
            var updated = await context.Set<RoleOperationPermission>()
                .Where(p => p.RoleId == SmallintKey(roleId) && p.OperationId == operId && p.RowVersion == rowVersion)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(p => p.PermissionInd, value)
                        .SetProperty(p => p.LastUpdateUserId, userId)
                        .SetProperty(p => p.LastUpdateDateTime, _ => DateTime.Now),
                    ct);
            return updated > 0 ? updated : throw new ConcurrencyConflictException("The permission was changed since it was read.");
        });

    // ---- Employees of a role ----

    public async Task<IReadOnlyList<RoleEmployeeDto>> GetRoleMembersAsync(int roleId, CancellationToken ct = default) =>
        await SelectEmployees(
            context.Set<Employee>().Where(e => context.Set<RoleEmployee>().Any(re => re.EmployeeId == e.EmployeeId && re.RoleId == SmallintKey(roleId))),
            ct);

    public async Task<IReadOnlyList<RoleEmployeeDto>> GetRoleCandidatesAsync(int roleId, string? filterBy, string? code, CancellationToken ct = default)
    {
        // @filterBy (varchar(5)) = 'type' / 'title' under the case-insensitive collation that ignores trailing spaces;
        // a filter with a NULL code, or an unknown filter, matched no employee.
        var filter = Cut(filterBy, 5)?.TrimEnd(' ');
        var filterCode = Cut(code, 5);
        var byType = string.Equals(filter, "type", StringComparison.OrdinalIgnoreCase);
        var byTitle = string.Equals(filter, "title", StringComparison.OrdinalIgnoreCase);
        if (filter is not null && (filterCode is null || (!byType && !byTitle)))
        {
            return [];
        }

        var employees = context.Set<Employee>()
            .Where(e => e.ActiveInd == "Y" && !context.Set<RoleEmployee>().Any(re => re.RoleId == SmallintKey(roleId) && re.EmployeeId == e.EmployeeId));
        if (byTitle)
        {
            employees = employees.Where(e => e.TitleCode == filterCode);
        }

        return await SelectEmployees(employees, ct, byType ? filterCode : null);
    }

    public async Task<IReadOnlyList<EmployeeTitleOption>> GetEmployeeTitlesAsync(CancellationToken ct = default) =>
        await context.Set<EmpTitle>()
            .OrderBy(t => t.EmpTitleDesc)
            .Select(t => new EmployeeTitleOption(t.EmpTitleCd.TrimEnd(), t.EmpTitleDesc.TrimEnd()))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<int>> GetActiveEmployeeIdsAsync(IReadOnlyCollection<int> employeeIds, CancellationToken ct = default)
    {
        var ids = employeeIds.ToArray();
        return await context.Set<Employee>().Where(e => e.ActiveInd == "Y" && ids.Contains(e.EmployeeId)).Select(e => e.EmployeeId).ToListAsync(ct);
    }

    public Task<EmployeeNameDto?> FindEmployeeAsync(int employeeId, CancellationToken ct = default) =>
        context.Set<Employee>()
            .Where(e => e.EmployeeId == employeeId)
            .Select(e => new EmployeeNameDto { EmployeeId = e.EmployeeId, EmployeeName = e.LastName.TrimEnd() + ", " + e.FirstName.TrimEnd(), ActiveIndicator = e.ActiveInd })
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<RoleOption>> GetEmployeeRolesAsync(int employeeId, CancellationToken ct = default) =>
        await (from re in context.Set<RoleEmployee>()
               join r in context.Set<Role>() on re.RoleId equals r.RoleId
               where re.EmployeeId == employeeId
               select new { RoleId = (int)r.RoleId, RoleName = r.RoleName.TrimEnd(), r.RoleDescription, r.ActiveIndicator })
            .Distinct()
            .OrderBy(r => r.RoleName)
            .Select(r => new RoleOption { RoleId = r.RoleId, RoleName = r.RoleName, RoleDesc = r.RoleDescription, ActiveInd = r.ActiveIndicator })
            .ToListAsync(ct);

    public async Task<IReadOnlyList<RoleMenuNodeDto>> GetRoleMenuTreeAsync(int roleId, CancellationToken ct = default) =>
        await (from p in context.Set<RoleOperationPermission>()
               join o in context.Set<Operation>() on p.OperationId equals o.OperationId
               join m in context.Set<Menu>() on new { MenuId = o.MenuId, Name = o.OperationName } equals new { MenuId = (short?)m.MenuId, Name = m.MenuName }
               where p.RoleId == SmallintKey(roleId)
               orderby m.MenuName
               select new RoleMenuNodeDto
               {
                   MenuId = m.MenuId,
                   ParentMenuId = m.ParentMenuId,
                   MenuName = m.MenuName.TrimEnd(),
                   DisplayMenuName = m.DisplayMenuName.TrimEnd(),
                   Permission = p.PermissionInd.TrimEnd()
               }).ToListAsync(ct);

    public async Task<IReadOnlyList<int>> GetRoleEmployeeIdsAsync(int roleId, CancellationToken ct = default) =>
        await context.Set<RoleEmployee>().Where(re => re.RoleId == SmallintKey(roleId)).Select(re => re.EmployeeId).ToListAsync(ct);

    /// <summary>Adds the member unless it is one already (false). A row added meanwhile by another user also gives false.</summary>
    public Task<bool> AddEmployeeRoleAsync(int roleId, int employeeId, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            if (await context.Set<RoleEmployee>().AnyAsync(re => re.RoleId == SmallintKey(roleId) && re.EmployeeId == employeeId, ct))
            {
                return false;
            }

            try
            {
                var member = new RoleEmployee
                {
                    RoleId = checked((short)roleId),
                    EmployeeId = employeeId,
                    LastUpdateUserId = userId,
                    LastUpdateDateTime = await DatabaseNowAsync(ct)
                };
                await SaveAddedAsync([member], ct);
                return true;
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException sql && Is(sql, 2601, 2627))
            {
                return false;
            }
        });

    public Task<bool> RemoveEmployeeRoleAsync(int roleId, int employeeId, CancellationToken ct = default) =>
        Translate(async () =>
            await context.Set<RoleEmployee>().Where(re => re.RoleId == SmallintKey(roleId) && re.EmployeeId == employeeId).ExecuteDeleteAsync(ct) > 0);

    public async Task<string> GetFormPermissionAsync(int employeeId, string menuName, CancellationToken ct = default)
    {
        var menu = Cut(menuName, 50);
        var rank = await (from re in context.Set<RoleEmployee>()
                          join p in context.Set<RoleOperationPermission>() on re.RoleId equals p.RoleId
                          join o in context.Set<Operation>() on p.OperationId equals o.OperationId
                          join m in context.Set<Menu>() on o.MenuId equals (short?)m.MenuId
                          where re.EmployeeId == employeeId && m.MenuName == menu && o.OperationName == menu
                          select (int?)(p.PermissionInd == "U" ? 0 : p.PermissionInd == "V" ? 1 : 2))
            .MinAsync(ct) ?? 2;
        return rank switch { 0 => "U", 1 => "V", _ => "N" };
    }

    // ---- Helpers ----

    /// <summary>The search as an exact id up to <paramref name="max"/> (the column type), or -1 (no row has it) otherwise.</summary>
    private static int IdOf(string search, int max) => int.TryParse(search, out var id) && id >= 0 && id <= max ? id : -1;

    private static async Task<PagedResult<T>> PageAsync<T>(IQueryable<T> rows, int page, int pageSize, CancellationToken ct)
    {
        var total = await rows.CountAsync(ct);
        var items = await rows.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<T>(items, page, pageSize, total);
    }

    private IQueryable<RoleDto> SelectRoles(IQueryable<Role> roles) =>
        roles.Select(r => new RoleDto
        {
            RoleId = r.RoleId,
            RoleName = r.RoleName.TrimEnd(),
            RoleDesc = r.RoleDescription,
            Comments = r.Comments,
            ActiveInd = r.ActiveIndicator,
            LastUpdateUserId = r.LastUpdateUserId,
            LastUpdateDt = r.LastUpdateDateTime,
            LastUpdateUserName = context.Set<Employee>()
                .Where(u => u.EmployeeId == r.LastUpdateUserId)
                .Select(u => u.EmployeeId.ToString() + " - " + u.LastName.TrimEnd() + ", " + u.FirstName.TrimEnd())
                .FirstOrDefault(),
            RowVersion = r.RowVersion,
            EmployeeCount = context.Set<RoleEmployee>().Count(re => re.RoleId == r.RoleId)
        });

    private IQueryable<MenuMasterDto> SelectMenus(IQueryable<Menu> menus) =>
        from m in menus
        join parent in context.Set<Menu>() on m.ParentMenuId equals (short?)parent.MenuId into parents
        from p in parents.DefaultIfEmpty()
        select new MenuMasterDto
        {
            MenuId = m.MenuId,
            MenuName = m.MenuName.TrimEnd(),
            MenuDesc = m.MenuDescription,
            DisplayMenuName = m.DisplayMenuName.TrimEnd(),
            ParentMenuId = m.ParentMenuId,
            ParentMenuName = p.MenuName.TrimEnd(),
            ActiveInd = m.ActiveInd,
            DisplayInd = m.DisplayInd,
            LastUpdateUserId = m.LastUpdateUserId,
            LastUpdateDt = m.LastUpdateDateTime,
            LastUpdateUserName = context.Set<Employee>()
                .Where(u => u.EmployeeId == m.LastUpdateUserId)
                .Select(u => u.EmployeeId.ToString() + " - " + u.LastName.TrimEnd() + ", " + u.FirstName.TrimEnd())
                .FirstOrDefault(),
            RowVersion = m.RowVersion,
            ChildCount = context.Set<Menu>().Count(c => c.ParentMenuId == m.MenuId && c.MenuId != m.MenuId)
        };

    /// <summary>Operations of an existing menu (inner join), every one ordered by menu and name, or the one asked for.</summary>
    private IQueryable<OperationDto> SelectOperations(int? operationId)
    {
        var rows = from o in context.Set<Operation>()
                   join m in context.Set<Menu>() on o.MenuId equals (short?)m.MenuId
                   select new { o, m };
        rows = operationId is { } id
            ? rows.Where(x => x.o.OperationId == id)
            : rows.OrderBy(x => x.m.MenuName).ThenBy(x => x.o.OperationName);
        return rows.Select(x => new OperationDto
        {
            OperId = x.o.OperationId,
            MenuId = (int)x.o.MenuId!,
            MenuName = x.m.MenuName.TrimEnd(),
            OperName = x.o.OperationName.TrimEnd(),
            ActiveInd = x.o.ActiveInd,
            LastUpdateUserId = x.o.LastUpdateUserId,
            LastUpdateDt = x.o.LastUpdateDateTime,
            LastUpdateUserName = context.Set<Employee>()
                .Where(u => u.EmployeeId == x.o.LastUpdateUserId)
                .Select(u => u.EmployeeId.ToString() + " - " + u.LastName.TrimEnd() + ", " + u.FirstName.TrimEnd())
                .FirstOrDefault(),
            RowVersion = x.o.RowVersion,
            IsMenuOperation = x.o.OperationName == x.m.MenuName
        });
    }

    /// <summary>
    /// The employees with each of their types (left join to emp_emp_type, DISTINCT), ordered by last name, first name
    /// and id; with a type code only the rows of that type.
    /// </summary>
    private async Task<IReadOnlyList<RoleEmployeeDto>> SelectEmployees(IQueryable<Employee> employees, CancellationToken ct, string? typeCode = null)
    {
        var rows = from e in employees
                   join type in context.Set<EmployeeEmployeeType>() on e.EmployeeId equals type.EmployeeId into types
                   from t in types.DefaultIfEmpty()
                   select new { e, t };
        if (typeCode is not null)
        {
            rows = rows.Where(x => x.t.EmployeeTypeCode == typeCode);
        }

        return await rows
            .Select(x => new
            {
                x.e.EmployeeId,
                FirstName = x.e.FirstName.TrimEnd(),
                LastName = x.e.LastName.TrimEnd(),
                EmployeeTypeCode = x.t.EmployeeTypeCode.TrimEnd(),
                EmployeeTitleCode = x.e.TitleCode!.TrimEnd(),
                ActiveIndicator = x.e.ActiveInd
            })
            .Distinct()
            .OrderBy(x => x.LastName).ThenBy(x => x.FirstName).ThenBy(x => x.EmployeeId)
            .Select(x => new RoleEmployeeDto
            {
                EmployeeId = x.EmployeeId,
                FirstName = x.FirstName,
                LastName = x.LastName,
                EmployeeTypeCode = x.EmployeeTypeCode,
                EmployeeTitleCode = x.EmployeeTitleCode,
                ActiveIndicator = x.ActiveIndicator
            })
            .ToListAsync(ct);
    }

    /// <summary>The database time (GETDATE()), which the legacy statements stamped on the rows they inserted.</summary>
    private async Task<DateTime> DatabaseNowAsync(CancellationToken ct) =>
        await context.Set<Employee>().Select(_ => (DateTime?)DateTime.Now).FirstOrDefaultAsync(ct) ?? DateTime.Now;

    /// <summary>Inserts the rows and detaches them afterwards (also on failure) so the request's shared context does not keep them.</summary>
    private async Task SaveAddedAsync<T>(IReadOnlyList<T> rows, CancellationToken ct)
        where T : class
    {
        try
        {
            context.Set<T>().AddRange(rows);
            await context.SaveChangesAsync(ct);
        }
        finally
        {
            foreach (var row in rows)
            {
                context.Entry(row).State = EntityState.Detached;
            }
        }
    }

    /// <summary>
    /// Locks the row and checks that it still has the version the user read (the procedure's own check is not reliable:
    /// RAISERROR 50010 has no sys.messages row). Raw SQL because EF Core cannot express the UPDLOCK, HOLDLOCK table hints
    /// that hold the row until the procedure has run.
    /// </summary>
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

    /// <summary>The value cut to the column length, as SqlClient cut the legacy statements' fixed-length parameters.</summary>
    private static string? Cut(string? value, int length) => value is { Length: var actual } && actual > length ? value[..length] : value;

    /// <summary>
    /// A role_id / menu_id (smallint) key. EF sends it as a smallint parameter, so an id outside that range becomes NULL,
    /// which matches no row, as the int comparison of the legacy statements did.
    /// </summary>
    private static short? SmallintKey(int? value) => value is >= short.MinValue and <= short.MaxValue ? (short?)value : null;

    /// <summary>
    /// SQL errors (thrown directly, or by SaveChanges inside a DbUpdateException) as the application's exceptions.
    /// usp_handle_exception re-raises a procedure's error as "2601: ..." with error number 50000, so the original
    /// number is read from the message too.
    /// </summary>
    private static async Task<T> Translate<T>(Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (Exception ex) when (Unwrap(ex) is { } sql && Map(sql) is { } mapped)
        {
            throw mapped;
        }
    }

    private static SqlException? Unwrap(Exception exception) =>
        exception as SqlException ?? (exception as DbUpdateException)?.InnerException as SqlException;

    private static Exception? Map(SqlException ex)
    {
        if (Is(ex, 2601, 2627) || ex.Message.Contains("ndx_", StringComparison.OrdinalIgnoreCase))
        {
            return new DuplicateKeyException("A row with the same name already exists.", ex);
        }

        if (Is(ex, 547))
        {
            return new ReferenceConstraintException("A foreign key rejected the change.", ex);
        }

        return ex.Message.Contains("50010", StringComparison.Ordinal)
            ? new ConcurrencyConflictException("The row was changed since it was read.", ex)
            : null;
    }

    private static bool Is(SqlException exception, params int[] numbers) =>
        numbers.Contains(exception.Number)
        || numbers.Any(n => exception.Message.StartsWith(n.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":", StringComparison.Ordinal));
}
