using System.ComponentModel;
using Acuative.InsideEdge.Domain.Identity;

namespace Acuative.InsideEdge.Application.Identity.Models;

/// <summary>
/// The permissions of one employee. Immutable, so the cache hands out the same instance instead of deserializing a copy
/// (hundreds of operations) on every authorized request.
/// </summary>
[ImmutableObject(true)]
public sealed record UserPermissions(IReadOnlyList<MenuPermission> Menus, IReadOnlyList<OperationPermission> Operations)
{
    public static UserPermissions Empty { get; } = new([], []);

    public PermissionLevel GetFormLevel(string menuName) => GetOperationLevel(menuName, menuName);

    public PermissionLevel GetOperationLevel(string menuName, string operationName) =>
        Operations
            .Where(o => string.Equals(o.MenuName, menuName, StringComparison.OrdinalIgnoreCase)
                     && string.Equals(o.OperationName, operationName, StringComparison.OrdinalIgnoreCase))
            .Select(o => o.Level)
            .DefaultIfEmpty(PermissionLevel.None)
            .Max();
}
