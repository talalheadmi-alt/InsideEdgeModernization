using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Catalog;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Results;
using Microsoft.Extensions.Logging;

namespace Acuative.InsideEdge.Application.Identity.Menus;

public interface IMenuService
{
    Task<Result<MenuTreeResponse>> GetMenuAsync(CancellationToken ct = default);
}

/// <summary>The signed-in user's legacy menu tree, with setup tables marked by their API route.</summary>
public sealed class MenuService(IMenuRepository menus, IPermissionService permissions, ICurrentUser currentUser, ILogger<MenuService> logger)
    : IMenuService
{
    public async Task<Result<MenuTreeResponse>> GetMenuAsync(CancellationToken ct = default)
    {
        if (currentUser.EmployeeId is not { } employeeId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var userPermissions = await permissions.GetAsync(employeeId, ct);
        var permitted = new Dictionary<int, PermissionLevel>();
        foreach (var menu in userPermissions.Menus.Where(m => m.Level != PermissionLevel.None))
        {
            permitted[menu.MenuId] = permitted.TryGetValue(menu.MenuId, out var level) && level > menu.Level ? level : menu.Level;
        }

        var all = await menus.GetAllAsync(ct);
        var items = MenuTreeBuilder.Build(all, permitted, name => SetupCatalog.FindByMenuName(name)?.Route, logger);
        return new MenuTreeResponse(items);
    }
}
