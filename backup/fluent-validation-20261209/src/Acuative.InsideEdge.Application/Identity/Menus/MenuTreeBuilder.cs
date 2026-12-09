using Acuative.InsideEdge.Domain.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Acuative.InsideEdge.Application.Identity.Menus;

/// <summary>
/// Builds the legacy menu tree the user may see:
/// <list type="bullet">
/// <item>permitted items (View or Update) plus every folder above them, even folders without their own permission;</item>
/// <item>an item is dropped when it or any folder above it is inactive or hidden (active_ind / display_ind);</item>
/// <item>an item whose parent row does not exist goes to the top level; parent loops are dropped;</item>
/// <item>children are sorted by display name, then menu id.</item>
/// </list>
/// </summary>
public static class MenuTreeBuilder
{
    public static IReadOnlyList<MenuNode> Build(
        IReadOnlyCollection<MenuEntry> menus,
        IReadOnlyDictionary<int, PermissionLevel> permitted,
        Func<string, string?> setupRouteFor,
        ILogger? logger = null)
    {
        ArgumentNullException.ThrowIfNull(menus);
        ArgumentNullException.ThrowIfNull(permitted);
        ArgumentNullException.ThrowIfNull(setupRouteFor);
        logger ??= NullLogger.Instance;

        var byId = new Dictionary<int, MenuEntry>();
        foreach (var menu in menus)
        {
            byId.TryAdd(menu.MenuId, menu);
        }

        var visible = new HashSet<int>();
        var detachedRoots = new HashSet<int>();

        foreach (var (menuId, level) in permitted)
        {
            if (level == PermissionLevel.None || !byId.TryGetValue(menuId, out var item))
            {
                continue;
            }

            var chain = new List<int>();
            var seen = new HashSet<int>();
            var current = item;
            var keep = true;
            int? detachedTop = null;

            while (true)
            {
                if (!seen.Add(current.MenuId))
                {
                    logger.LogWarning("The legacy menu has a parent loop at menu {MenuId}; menu {ItemId} is not shown.", current.MenuId, menuId);
                    keep = false;
                    break;
                }

                if (!current.IsActive || !current.IsDisplayed)
                {
                    keep = false;
                    break;
                }

                chain.Add(current.MenuId);
                if (current.ParentMenuId is not { } parentId || parentId == 0)
                {
                    break;
                }

                if (!byId.TryGetValue(parentId, out var parent))
                {
                    logger.LogWarning("Menu {MenuId} refers to the missing parent menu {ParentId}; it is shown at the top level.", current.MenuId, parentId);
                    detachedTop = current.MenuId;
                    break;
                }

                current = parent;
            }

            if (keep)
            {
                visible.UnionWith(chain);
                if (detachedTop is { } top)
                {
                    detachedRoots.Add(top);
                }
            }
        }

        bool IsRoot(MenuEntry menu) =>
            menu.ParentMenuId is null or 0 || detachedRoots.Contains(menu.MenuId) || !visible.Contains(menu.ParentMenuId.Value);

        var childrenOf = visible
            .Select(id => byId[id])
            .Where(menu => !IsRoot(menu))
            .GroupBy(menu => menu.ParentMenuId!.Value)
            .ToDictionary(group => group.Key, group => group.ToList());

        MenuNode ToNode(MenuEntry menu) => new(
            menu.MenuId,
            menu.MenuName,
            menu.DisplayName,
            permitted.GetValueOrDefault(menu.MenuId, PermissionLevel.None),
            setupRouteFor(menu.MenuName),
            Sort(childrenOf.GetValueOrDefault(menu.MenuId) ?? []).Select(ToNode).ToList());

        return Sort(visible.Select(id => byId[id]).Where(IsRoot)).Select(ToNode).ToList();
    }

    private static IEnumerable<MenuEntry> Sort(IEnumerable<MenuEntry> menus) =>
        menus.OrderBy(menu => menu.DisplayName, StringComparer.InvariantCultureIgnoreCase).ThenBy(menu => menu.MenuId);
}
