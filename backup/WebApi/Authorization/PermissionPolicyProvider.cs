using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace InsideEdge.WebApi.Authorization;

internal sealed class PermissionPolicyProvider(IOptions<AuthorizationOptions> options) : IAuthorizationPolicyProvider
{
    private readonly DefaultAuthorizationPolicyProvider _fallback = new(options);

    public Task<AuthorizationPolicy> GetDefaultPolicyAsync() => _fallback.GetDefaultPolicyAsync();

    public Task<AuthorizationPolicy?> GetFallbackPolicyAsync() => _fallback.GetFallbackPolicyAsync();

    public Task<AuthorizationPolicy?> GetPolicyAsync(string policyName) =>
        HasPermissionAttribute.TryParsePolicy(policyName, out var menuName, out var level)
            ? Task.FromResult<AuthorizationPolicy?>(AuthorizationPolicies.Permission(menuName, level))
            : _fallback.GetPolicyAsync(policyName);
}
