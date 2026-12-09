using Acuative.InsideEdge.Domain.Identity;

namespace Acuative.InsideEdge.WebApi.Authorization;

internal static class PermissionEndpointExtensions
{
    public static TBuilder RequirePermission<TBuilder>(this TBuilder builder, string menuName, PermissionLevel level)
        where TBuilder : IEndpointConventionBuilder
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(menuName);
        return builder.RequireAuthorization(AuthorizationPolicies.Permission(menuName, level));
    }

    /// <summary>A legacy sub-form permission: the operation <paramref name="operationName"/> of the menu item <paramref name="menuName"/>.</summary>
    public static TBuilder RequirePermission<TBuilder>(this TBuilder builder, string menuName, string operationName, PermissionLevel level)
        where TBuilder : IEndpointConventionBuilder
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(menuName);
        ArgumentException.ThrowIfNullOrWhiteSpace(operationName);
        return builder.RequireAuthorization(AuthorizationPolicies.Permission(menuName, level, operationName));
    }
}
