using Acuative.InsideEdge.Domain.Identity;

namespace Acuative.InsideEdge.Application.Identity.Models;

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
