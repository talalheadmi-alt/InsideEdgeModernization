using System.Globalization;
using Acuative.InsideEdge.Application.Interfaces.Caching;

namespace Acuative.InsideEdge.Application.Identity;

/// <summary>
/// Keys and tags of the cached legacy security data: the permissions of one employee (<see cref="PermissionService"/>,
/// built from role_emp, role_oper_perm, operation and menu) and the menu rows (MenuRepository).
/// </summary>
public static class PermissionCache
{
    /// <summary>Tag of every cached employee permission set.</summary>
    public const string PermissionTag = "permissions";

    /// <summary>Tag of the cached rows of dbo.menu.</summary>
    public const string MenuTag = "menus";

    public static string KeyFor(int employeeId) => "permissions:" + employeeId.ToString(CultureInfo.InvariantCulture);
}

/// <summary>
/// Drops cached permissions and menus after a write to role, role_emp, role_oper_perm, operation or menu, so the change
/// applies on the next request instead of after the cache lifetime. It does not change how permissions are evaluated.
/// </summary>
public interface IPermissionCacheInvalidator
{
    /// <summary>The permissions of these employees (role_emp changes).</summary>
    Task InvalidateEmployeesAsync(IEnumerable<int> employeeIds, CancellationToken ct = default);

    /// <summary>The permissions of every employee (role, role_oper_perm and operation changes).</summary>
    Task InvalidateAllPermissionsAsync(CancellationToken ct = default);

    /// <summary>The menu rows and every employee's permissions (menu changes; the permissions join the menu).</summary>
    Task InvalidateMenusAsync(CancellationToken ct = default);
}

public sealed class PermissionCacheInvalidator(ICacheService cache) : IPermissionCacheInvalidator
{
    public async Task InvalidateEmployeesAsync(IEnumerable<int> employeeIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(employeeIds);

        foreach (var employeeId in employeeIds.Distinct())
        {
            await cache.RemoveAsync(PermissionCache.KeyFor(employeeId), ct);
        }
    }

    public Task InvalidateAllPermissionsAsync(CancellationToken ct = default) => cache.RemoveByTagAsync(PermissionCache.PermissionTag, ct);

    public async Task InvalidateMenusAsync(CancellationToken ct = default)
    {
        await cache.RemoveByTagAsync(PermissionCache.MenuTag, ct);
        await cache.RemoveByTagAsync(PermissionCache.PermissionTag, ct);
    }
}
