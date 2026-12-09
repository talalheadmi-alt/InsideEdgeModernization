using InsideEdge.Domain.Identity;
using Microsoft.AspNetCore.Authorization;

namespace InsideEdge.WebApi.Authorization;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
public sealed class HasPermissionAttribute : AuthorizeAttribute
{
    public const string PolicyPrefix = "perm:";

    public HasPermissionAttribute(string menuName, PermissionLevel level)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(menuName);

        MenuName = menuName;
        Level = level;
        Policy = $"{PolicyPrefix}{menuName}|{level}";
    }

    public string MenuName { get; }

    public PermissionLevel Level { get; }

    public static bool TryParsePolicy(string policyName, out string menuName, out PermissionLevel level)
    {
        menuName = string.Empty;
        level = PermissionLevel.None;

        if (string.IsNullOrEmpty(policyName) || !policyName.StartsWith(PolicyPrefix, StringComparison.Ordinal))
        {
            return false;
        }

        var separator = policyName.LastIndexOf('|');
        if (separator <= PolicyPrefix.Length)
        {
            return false;
        }

        menuName = policyName[PolicyPrefix.Length..separator];
        return Enum.TryParse(policyName[(separator + 1)..], out level);
    }
}
