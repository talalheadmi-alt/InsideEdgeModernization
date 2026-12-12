using System.ComponentModel;
using Acuative.InsideEdge.Application.Identity.Menus;
using Acuative.InsideEdge.Application.Interfaces.Caching;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Domain.Common;
using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories;

/// <summary>All rows of dbo.menu, cached for 10 minutes (the menu rarely changes).</summary>
public sealed class MenuRepository(AppDbContext context, ICacheService cache) : IMenuRepository
{
    public const string CacheKey = "menus:all";
    public const string CacheTag = Application.Identity.PermissionCache.MenuTag;
    public static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(10);

    private static readonly string[] Tags = [CacheTag];

    public async Task<IReadOnlyList<MenuEntry>> GetAllAsync(CancellationToken ct = default) =>
        (await cache.GetOrCreateAsync(CacheKey, async token => new MenuRows(await LoadAsync(token)), CacheDuration, Tags, ct)).Items;

    private async Task<IReadOnlyList<MenuEntry>> LoadAsync(CancellationToken ct)
    {
        var rows = await context.Set<Menu>()
            .AsNoTracking()
            .Select(m => new { m.MenuId, m.ParentMenuId, m.MenuName, m.DisplayMenuName, m.ActiveInd, m.DisplayInd })
            .ToListAsync(ct);

        return rows
            .Select(m => new MenuEntry(
                m.MenuId,
                m.ParentMenuId,
                m.MenuName.Trim(),
                m.DisplayMenuName.Trim(),
                string.Equals(m.ActiveInd?.Trim(), ActiveFlag.Yes, StringComparison.OrdinalIgnoreCase),
                string.Equals(m.DisplayInd?.Trim(), ActiveFlag.Yes, StringComparison.OrdinalIgnoreCase)))
            .ToList();
    }

    /// <summary>Cache entry: immutable, so the cache reuses it instead of deserializing the menu on every read.</summary>
    [ImmutableObject(true)]
    private sealed record MenuRows(IReadOnlyList<MenuEntry> Items);
}
