using Acuative.InsideEdge.Domain.Identity;

namespace Acuative.InsideEdge.Application.Identity.Models;

public sealed record MenuPermission(int MenuId, int ParentMenuId, string MenuName, string DisplayName, PermissionLevel Level);
