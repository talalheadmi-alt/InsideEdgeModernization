namespace Acuative.InsideEdge.Application.Identity.Models;

public sealed record CurrentUserResponse(
    AuthenticatedUser User,
    DateTime? PreviousLoginAt,
    string? PreviousLoginIpAddress,
    IReadOnlyList<MenuPermission> Menus,
    IReadOnlyList<OperationPermission> Operations);
