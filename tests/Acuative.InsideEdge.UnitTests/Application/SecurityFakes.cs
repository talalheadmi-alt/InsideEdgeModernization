using System.Data;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Caching;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Security.Contracts;
using Acuative.InsideEdge.Application.Setup.Security.Persistence;
using Acuative.InsideEdge.SharedKernel.Paging;

namespace Acuative.InsideEdge.UnitTests.Application;

/// <summary>
/// An in-memory copy of the legacy security tables (role, menu, operation, role_oper_perm, role_emp) behind the security
/// queries and store. Row versions are bumped on every write; <see cref="Snapshot"/> and <see cref="Restore"/> let the
/// unit of work roll a failed transaction back.
/// </summary>
internal sealed class FakeSecurityDb : ISecurityQueries, ISecurityStore
{
    private int _version = 1;

    public List<Role> Roles { get; private set; } = [];

    public List<Menu> Menus { get; private set; } = [];

    public List<Operation> Operations { get; private set; } = [];

    public List<Permission> Permissions { get; private set; } = [];

    public List<(int RoleId, int EmployeeId)> RoleEmployees { get; private set; } = [];

    public Dictionary<int, (string Name, bool Active, string Type, string Title)> Employees { get; } = new();

    public List<string> Writes { get; } = [];

    public sealed record Role(int RoleId, string Name, string? Desc, string? Comments, string Active, byte[] Version);

    public sealed record Menu(int MenuId, string Name, string Display, int? ParentId, string Active, string Displayed, byte[] Version);

    public sealed record Operation(int OperId, int MenuId, string Name, string Active, byte[] Version);

    public sealed record Permission(int RoleId, int OperId, string Level, byte[] Version);

    public byte[] NextVersion() => BitConverter.GetBytes((long)_version++);

    public (List<Role>, List<Menu>, List<Operation>, List<Permission>, List<(int, int)>) Snapshot() =>
        (Roles.ToList(), Menus.ToList(), Operations.ToList(), Permissions.ToList(), RoleEmployees.ToList());

    public void Restore((List<Role> Roles, List<Menu> Menus, List<Operation> Operations, List<Permission> Permissions, List<(int, int)> RoleEmployees) state)
    {
        (Roles, Menus, Operations, Permissions, RoleEmployees) = (state.Roles, state.Menus, state.Operations, state.Permissions, state.RoleEmployees);
    }

    /// <summary>A role with a menu operation per menu, all at the given level.</summary>
    public FakeSecurityDb AddRole(int roleId, string name, string level = "N")
    {
        Roles.Add(new Role(roleId, name, null, null, "Y", NextVersion()));
        foreach (var operation in Operations)
        {
            Permissions.Add(new Permission(roleId, operation.OperId, level, NextVersion()));
        }

        return this;
    }

    public FakeSecurityDb AddMenu(int menuId, string name, int? parentId = null)
    {
        Menus.Add(new Menu(menuId, name, name, parentId, "Y", "Y", NextVersion()));
        AddOperation(menuId * 10, menuId, name);
        return this;
    }

    public FakeSecurityDb AddOperation(int operId, int menuId, string name)
    {
        Operations.Add(new Operation(operId, menuId, name, "Y", NextVersion()));
        foreach (var role in Roles)
        {
            Permissions.Add(new Permission(role.RoleId, operId, "N", NextVersion()));
        }

        return this;
    }

    public FakeSecurityDb Grant(int roleId, string operationName, string level)
    {
        var operation = Operations.Single(o => o.Name == operationName);
        var index = Permissions.FindIndex(p => p.RoleId == roleId && p.OperId == operation.OperId);
        Permissions[index] = Permissions[index] with { Level = level };
        return this;
    }

    public FakeSecurityDb Assign(int roleId, int employeeId)
    {
        RoleEmployees.Add((roleId, employeeId));
        return this;
    }

    public FakeSecurityDb AddEmployee(int employeeId, string name, bool active = true, string type = "TECH", string title = "ENG")
    {
        Employees[employeeId] = (name, active, type, title);
        return this;
    }

    public byte[] VersionOf(int roleId, int operId) => Permissions.Single(p => p.RoleId == roleId && p.OperId == operId).Version;

    // ---- ISecurityQueries ----

    public Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<RoleDto>>(Roles.OrderBy(r => r.Name).Select(ToDto).ToList());

    public Task<PagedResult<RoleDto>> GetRolePageAsync(string? search, int page, int pageSize, CancellationToken ct = default) =>
        Page(Roles.Where(r => search is null || Matches(r.RoleId, search, r.Name, r.Desc)).OrderBy(r => r.Name).ThenBy(r => r.RoleId).Select(ToDto), page, pageSize);

    public Task<RoleDto?> FindRoleAsync(int roleId, CancellationToken ct = default) =>
        Task.FromResult(Roles.Where(r => r.RoleId == roleId).Select(ToDto).FirstOrDefault());

    public Task<bool> RoleNameExistsAsync(string roleName, int? excludeRoleId, CancellationToken ct = default) =>
        Task.FromResult(Roles.Any(r => Same(r.Name, roleName) && r.RoleId != excludeRoleId));

    public Task<IReadOnlyList<RoleOption>> GetRoleOptionsAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<RoleOption>>(Roles.OrderBy(r => r.Name).Select(r => new RoleOption { RoleId = r.RoleId, RoleName = r.Name, ActiveInd = r.Active }).ToList());

    public Task<IReadOnlyList<MenuMasterDto>> GetMenusAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<MenuMasterDto>>(Menus.OrderBy(m => m.Name).Select(ToDto).ToList());

    public Task<PagedResult<MenuMasterDto>> GetMenuPageAsync(string? search, int page, int pageSize, CancellationToken ct = default) =>
        Page(
            Menus.Where(m => search is null || Matches(m.MenuId, search, m.Name, m.Display, Menus.FirstOrDefault(p => p.MenuId == m.ParentId)?.Name))
                .OrderBy(m => m.Name).ThenBy(m => m.MenuId).Select(ToDto),
            page,
            pageSize);

    public Task<MenuMasterDto?> FindMenuAsync(int menuId, CancellationToken ct = default) =>
        Task.FromResult(Menus.Where(m => m.MenuId == menuId).Select(ToDto).FirstOrDefault());

    public Task<IReadOnlyList<MenuOption>> GetMenuOptionsAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<MenuOption>>(Menus.OrderBy(m => m.Name).Select(m => new MenuOption { MenuId = m.MenuId, MenuName = m.Name, ParentMenuId = m.ParentId }).ToList());

    public Task<bool> MenuNameExistsAsync(string menuName, int? excludeMenuId, CancellationToken ct = default) =>
        Task.FromResult(Menus.Any(m => Same(m.Name, menuName) && m.MenuId != excludeMenuId));

    public Task<IReadOnlyList<OperationDto>> GetOperationsAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<OperationDto>>(Operations.Select(ToDto).ToList());

    public Task<PagedResult<OperationDto>> GetOperationPageAsync(
        string? search, bool includeMenuOperations, int page, int pageSize, CancellationToken ct = default) =>
        Page(
            Operations.Select(ToDto)
                .Where(o => (includeMenuOperations || !o.IsMenuOperation) && (search is null || Matches(o.OperId, search, o.OperName, o.MenuName)))
                .OrderBy(o => o.MenuName).ThenBy(o => o.OperName).ThenBy(o => o.OperId),
            page,
            pageSize);

    public Task<OperationDto?> FindOperationAsync(int operId, CancellationToken ct = default) =>
        Task.FromResult(Operations.Where(o => o.OperId == operId).Select(ToDto).FirstOrDefault());

    public Task<bool> OperationNameExistsAsync(string operName, int? excludeOperId, CancellationToken ct = default) =>
        Task.FromResult(Operations.Any(o => Same(o.Name, operName) && o.OperId != excludeOperId));

    public Task<IReadOnlyList<RolePermissionRow>> GetRolePermissionsAsync(int roleId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<RolePermissionRow>>(
            (from p in Permissions
             where p.RoleId == roleId
             join o in Operations on p.OperId equals o.OperId
             join m in Menus on o.MenuId equals m.MenuId
             select new RolePermissionRow
             {
                 OperId = o.OperId, MenuId = m.MenuId, MenuName = m.Name, DisplayMenuName = m.Display, ParentMenuId = m.ParentId,
                 OperName = o.Name, Permission = p.Level, RowVersion = p.Version
             }).ToList());

    public Task<IReadOnlyList<RoleEmployeeDto>> GetRoleMembersAsync(int roleId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<RoleEmployeeDto>>(RoleEmployees.Where(r => r.RoleId == roleId).Select(r => Employee(r.EmployeeId)).ToList());

    public Task<IReadOnlyList<RoleEmployeeDto>> GetRoleCandidatesAsync(int roleId, string? filterBy, string? code, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<RoleEmployeeDto>>(Employees
            .Where(e => e.Value.Active && !RoleEmployees.Contains((roleId, e.Key)))
            .Where(e => filterBy is null || (filterBy == "type" ? e.Value.Type == code : e.Value.Title == code))
            .Select(e => Employee(e.Key))
            .ToList());

    public Task<IReadOnlyList<EmployeeTitleOption>> GetEmployeeTitlesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<EmployeeTitleOption>>([new("ENG", "ENGINEER")]);

    public Task<IReadOnlyList<int>> GetActiveEmployeeIdsAsync(IReadOnlyCollection<int> employeeIds, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<int>>(employeeIds.Where(id => Employees.TryGetValue(id, out var e) && e.Active).ToList());

    public Task<EmployeeNameDto?> FindEmployeeAsync(int employeeId, CancellationToken ct = default) =>
        Task.FromResult(Employees.TryGetValue(employeeId, out var e)
            ? new EmployeeNameDto { EmployeeId = employeeId, EmployeeName = e.Name, ActiveIndicator = e.Active ? "Y" : "N" }
            : null);

    public Task<IReadOnlyList<RoleOption>> GetEmployeeRolesAsync(int employeeId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<RoleOption>>(RoleEmployees.Where(r => r.EmployeeId == employeeId)
            .Select(r => Roles.Single(role => role.RoleId == r.RoleId))
            .OrderBy(r => r.Name)
            .Select(r => new RoleOption { RoleId = r.RoleId, RoleName = r.Name, ActiveInd = r.Active })
            .ToList());

    public Task<IReadOnlyList<RoleMenuNodeDto>> GetRoleMenuTreeAsync(int roleId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<RoleMenuNodeDto>>(
            (from p in Permissions
             where p.RoleId == roleId
             join o in Operations on p.OperId equals o.OperId
             join m in Menus on o.MenuId equals m.MenuId
             where o.Name == m.Name
             select new RoleMenuNodeDto { MenuId = m.MenuId, ParentMenuId = m.ParentId, MenuName = m.Name, DisplayMenuName = m.Display, Permission = p.Level }).ToList());

    public Task<IReadOnlyList<int>> GetRoleEmployeeIdsAsync(int roleId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<int>>(RoleEmployees.Where(r => r.RoleId == roleId).Select(r => r.EmployeeId).ToList());

    // ---- ISecurityStore ----

    public Task<int> InsertRoleAsync(RoleValues values, int userId, CancellationToken ct = default)
    {
        var id = Roles.Count == 0 ? 1 : Roles.Max(r => r.RoleId) + 1;
        AddRole(id, values.RoleName);
        Roles[^1] = Roles[^1] with { Desc = values.RoleDesc, Comments = values.Comments, Active = values.ActiveInd };
        Writes.Add($"insert role {id} by {userId}");
        return Task.FromResult(id);
    }

    public Task UpdateRoleAsync(int roleId, RoleValues values, byte[] rowVersion, int userId, CancellationToken ct = default)
    {
        var index = Roles.FindIndex(r => r.RoleId == roleId && r.Version.SequenceEqual(rowVersion));
        if (index < 0)
        {
            throw new ConcurrencyConflictException("changed");
        }

        Roles[index] = Roles[index] with { Name = values.RoleName, Desc = values.RoleDesc, Comments = values.Comments, Active = values.ActiveInd, Version = NextVersion() };
        Writes.Add($"update role {roleId}");
        return Task.CompletedTask;
    }

    public Task<bool> DeleteRoleAsync(int roleId, CancellationToken ct = default)
    {
        Permissions.RemoveAll(p => p.RoleId == roleId);
        RoleEmployees.RemoveAll(r => r.RoleId == roleId);
        Writes.Add($"delete role {roleId}");
        return Task.FromResult(Roles.RemoveAll(r => r.RoleId == roleId) > 0);
    }

    public Task<int> InsertMenuAsync(MenuValues values, int userId, CancellationToken ct = default)
    {
        var id = Menus.Max(m => m.MenuId) + 1;
        Menus.Add(new Menu(id, values.MenuName, values.DisplayMenuName, values.ParentMenuId, values.ActiveInd, values.DisplayInd, NextVersion()));
        AddOperation(id * 10, id, values.MenuName);
        Writes.Add($"insert menu {id}");
        return Task.FromResult(id);
    }

    public Task UpdateMenuAsync(int menuId, MenuValues values, byte[] rowVersion, int userId, CancellationToken ct = default)
    {
        var index = Menus.FindIndex(m => m.MenuId == menuId && m.Version.SequenceEqual(rowVersion));
        if (index < 0)
        {
            throw new ConcurrencyConflictException("changed");
        }

        var oldName = Menus[index].Name;
        Menus[index] = new Menu(menuId, values.MenuName, values.DisplayMenuName, values.ParentMenuId, values.ActiveInd, values.DisplayInd, NextVersion());
        var operation = Operations.FindIndex(o => o.MenuId == menuId && o.Name == oldName);
        if (operation >= 0)
        {
            Operations[operation] = Operations[operation] with { Name = values.MenuName };
        }

        Writes.Add($"update menu {menuId}");
        return Task.CompletedTask;
    }

    public Task DeleteMenuAsync(int menuId, int userId, CancellationToken ct = default)
    {
        var operations = Operations.Where(o => o.MenuId == menuId).Select(o => o.OperId).ToHashSet();
        Permissions.RemoveAll(p => operations.Contains(p.OperId));
        Operations.RemoveAll(o => o.MenuId == menuId);
        Menus.RemoveAll(m => m.MenuId == menuId);
        Writes.Add($"delete menu {menuId}");
        return Task.CompletedTask;
    }

    public Task<int> InsertOperationAsync(OperationValues values, int userId, CancellationToken ct = default)
    {
        var id = Operations.Max(o => o.OperId) + 1;
        AddOperation(id, values.MenuId, values.OperName);
        Writes.Add($"insert operation {id}");
        return Task.FromResult(id);
    }

    public Task UpdateOperationAsync(int operId, OperationValues values, byte[] rowVersion, int userId, CancellationToken ct = default)
    {
        var index = Operations.FindIndex(o => o.OperId == operId && o.Version.SequenceEqual(rowVersion));
        if (index < 0)
        {
            throw new ConcurrencyConflictException("changed");
        }

        Operations[index] = new Operation(operId, values.MenuId, values.OperName, values.ActiveInd, NextVersion());
        Writes.Add($"update operation {operId}");
        return Task.CompletedTask;
    }

    public Task DeleteOperationAsync(int operId, int userId, CancellationToken ct = default)
    {
        Permissions.RemoveAll(p => p.OperId == operId);
        Operations.RemoveAll(o => o.OperId == operId);
        Writes.Add($"delete operation {operId}");
        return Task.CompletedTask;
    }

    public Task UpdatePermissionAsync(int roleId, int operId, string permission, byte[] rowVersion, int userId, CancellationToken ct = default)
    {
        var index = Permissions.FindIndex(p => p.RoleId == roleId && p.OperId == operId && p.Version.SequenceEqual(rowVersion));
        if (index < 0)
        {
            throw new ConcurrencyConflictException("changed");
        }

        Permissions[index] = Permissions[index] with { Level = permission, Version = NextVersion() };
        Writes.Add($"permission {roleId}/{operId}={permission} by {userId}");
        return Task.CompletedTask;
    }

    public Task<bool> AddEmployeeRoleAsync(int roleId, int employeeId, int userId, CancellationToken ct = default)
    {
        if (RoleEmployees.Contains((roleId, employeeId)))
        {
            return Task.FromResult(false);
        }

        RoleEmployees.Add((roleId, employeeId));
        Writes.Add($"add {employeeId} to {roleId}");
        return Task.FromResult(true);
    }

    public Task<bool> RemoveEmployeeRoleAsync(int roleId, int employeeId, CancellationToken ct = default)
    {
        Writes.Add($"remove {employeeId} from {roleId}");
        return Task.FromResult(RoleEmployees.Remove((roleId, employeeId)));
    }

    public Task<string> GetFormPermissionAsync(int employeeId, string menuName, CancellationToken ct = default)
    {
        var levels = (from re in RoleEmployees
                      where re.EmployeeId == employeeId
                      join p in Permissions on re.RoleId equals p.RoleId
                      join o in Operations on p.OperId equals o.OperId
                      join m in Menus on o.MenuId equals m.MenuId
                      where Same(m.Name, menuName) && Same(o.Name, menuName)
                      select p.Level).ToList();
        return Task.FromResult(levels.Contains("U") ? "U" : levels.Contains("V") ? "V" : "N");
    }

    private RoleEmployeeDto Employee(int id) =>
        new() { EmployeeId = id, LastName = Employees[id].Name, EmployeeTypeCode = Employees[id].Type, EmployeeTitleCode = Employees[id].Title, ActiveIndicator = Employees[id].Active ? "Y" : "N" };

    private RoleDto ToDto(Role r) => new()
    {
        RoleId = r.RoleId, RoleName = r.Name, RoleDesc = r.Desc, Comments = r.Comments, ActiveInd = r.Active, RowVersion = r.Version,
        EmployeeCount = RoleEmployees.Count(e => e.RoleId == r.RoleId)
    };

    private MenuMasterDto ToDto(Menu m) => new()
    {
        MenuId = m.MenuId, MenuName = m.Name, DisplayMenuName = m.Display, ParentMenuId = m.ParentId, ActiveInd = m.Active, DisplayInd = m.Displayed,
        RowVersion = m.Version, ChildCount = Menus.Count(c => c.ParentId == m.MenuId && c.MenuId != m.MenuId)
    };

    private OperationDto ToDto(Operation o)
    {
        var menu = Menus.Single(m => m.MenuId == o.MenuId);
        return new OperationDto { OperId = o.OperId, MenuId = o.MenuId, MenuName = menu.Name, OperName = o.Name, ActiveInd = o.Active, RowVersion = o.Version, IsMenuOperation = Same(o.Name, menu.Name) };
    }

    private static bool Matches(int id, string search, params string?[] texts) =>
        id.ToString(System.Globalization.CultureInfo.InvariantCulture) == search
        || texts.Any(t => t is not null && t.Contains(search, StringComparison.OrdinalIgnoreCase));

    private static Task<PagedResult<T>> Page<T>(IEnumerable<T> rows, int page, int pageSize)
    {
        var all = rows.ToList();
        return Task.FromResult(new PagedResult<T>(all.Skip((page - 1) * pageSize).Take(pageSize).ToList(), page, pageSize, all.Count));
    }

    private static bool Same(string a, string b) => string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);
}

/// <summary>A unit of work over <see cref="FakeSecurityDb"/> that restores the tables when the operation throws (a rollback).</summary>
internal sealed class RollbackUnitOfWork(FakeSecurityDb db) : IUnitOfWork
{
    public int Transactions { get; private set; }

    public int Rollbacks { get; private set; }

    public IGenericRepository<T> Repository<T>() where T : class => throw new NotSupportedException();

    public IDapperContext Dapper => throw new NotSupportedException();

    public bool HasActiveTransaction => false;

    public Task<int> SaveChangesAsync(CancellationToken ct = default) => Task.FromResult(0);

    public Task BeginTransactionAsync(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, CancellationToken ct = default) => Task.CompletedTask;

    public Task CommitTransactionAsync(CancellationToken ct = default) => Task.CompletedTask;

    public Task RollbackTransactionAsync(CancellationToken ct = default) => Task.CompletedTask;

    public Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, CancellationToken ct = default) =>
        ExecuteInTransactionAsync(async token =>
        {
            await operation(token);
            return true;
        }, isolationLevel, ct);

    public async Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, CancellationToken ct = default)
    {
        Transactions++;
        var snapshot = db.Snapshot();
        try
        {
            return await operation(ct);
        }
        catch
        {
            db.Restore(snapshot);
            Rollbacks++;
            throw;
        }
    }
}

/// <summary>Records which permission cache entries were dropped.</summary>
internal sealed class RecordingInvalidator : IPermissionCacheInvalidator
{
    public List<int> Employees { get; } = [];

    public int AllPermissions { get; private set; }

    public int Menus { get; private set; }

    public Task InvalidateEmployeesAsync(IEnumerable<int> employeeIds, CancellationToken ct = default)
    {
        Employees.AddRange(employeeIds);
        return Task.CompletedTask;
    }

    public Task InvalidateAllPermissionsAsync(CancellationToken ct = default)
    {
        AllPermissions++;
        return Task.CompletedTask;
    }

    public Task InvalidateMenusAsync(CancellationToken ct = default)
    {
        Menus++;
        return Task.CompletedTask;
    }
}

/// <summary>Records the cache removals of <see cref="PermissionCacheInvalidator"/>.</summary>
internal sealed class RecordingCache : ICacheService
{
    public List<string> Removed { get; } = [];

    public List<string> RemovedTags { get; } = [];

    public Task<T> GetOrCreateAsync<T>(string key, Func<CancellationToken, Task<T>> factory, TimeSpan? expiration = null, IReadOnlyCollection<string>? tags = null, CancellationToken ct = default) =>
        factory(ct);

    public Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, IReadOnlyCollection<string>? tags = null, CancellationToken ct = default) => Task.CompletedTask;

    public Task RemoveAsync(string key, CancellationToken ct = default)
    {
        Removed.Add(key);
        return Task.CompletedTask;
    }

    public Task RemoveByTagAsync(string tag, CancellationToken ct = default)
    {
        RemovedTags.Add(tag);
        return Task.CompletedTask;
    }
}
