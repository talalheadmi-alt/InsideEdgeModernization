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
}
