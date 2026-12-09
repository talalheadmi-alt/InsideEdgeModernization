using Acuative.InsideEdge.Domain.Identity;

namespace Acuative.InsideEdge.Application.Identity.Menus;

/// <summary>One row of the legacy menu table.</summary>
public sealed record MenuEntry(int MenuId, int? ParentMenuId, string MenuName, string DisplayName, bool IsActive, bool IsDisplayed);

/// <summary>An item of the user's menu tree. Level is None for folders shown only because something inside is permitted.</summary>
public sealed record MenuNode(
    int MenuId,
    string MenuName,
    string DisplayName,
    PermissionLevel Level,
    string? SetupRoute,
    IReadOnlyList<MenuNode> Children);

public sealed record MenuTreeResponse(IReadOnlyList<MenuNode> Items);
