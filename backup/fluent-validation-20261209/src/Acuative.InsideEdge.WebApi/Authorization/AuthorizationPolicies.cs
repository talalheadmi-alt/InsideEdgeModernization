using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Domain.Identity;
using Microsoft.AspNetCore.Authorization;

namespace Acuative.InsideEdge.WebApi.Authorization;

internal static class AuthorizationPolicies
{
    public const string PasswordChange = "PasswordChange";

    public static AuthorizationPolicy Default { get; } = Build();

    public static AuthorizationPolicy Permission(string menuName, PermissionLevel level, string? operationName = null) =>
        Build(new PermissionRequirement(menuName, operationName, level));

    private static AuthorizationPolicy Build(params IAuthorizationRequirement[] requirements)
    {
        var builder = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .RequireAssertion(context => !context.User.HasClaim(InsideEdgeClaimTypes.PasswordChangeRequired, "true"));

        return requirements.Length == 0 ? builder.Build() : builder.AddRequirements(requirements).Build();
    }
}
