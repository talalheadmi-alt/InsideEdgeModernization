using System.Globalization;
using System.Reflection;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Setup.Security.Persistence;
using Acuative.InsideEdge.Application.Setup.Shared;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Security.Services;

/// <summary>Field rules and the self-lockout guard shared by the Maintain > System > Security screens.</summary>
internal static class SecurityRules
{
    public const string Yes = "Y";
    public const string No = "N";

    /// <summary>The legacy permission codes of role_oper_perm.</summary>
    public static readonly IReadOnlyList<string> Permissions = ["U", "V", "N"];

    /// <summary>The legacy menu names the portal's API checks permissions by (LegacyMenus constants).</summary>
    public static readonly IReadOnlySet<string> PortalMenuNames = typeof(LegacyMenus)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(f => f is { IsLiteral: true, IsInitOnly: false } && f.FieldType == typeof(string))
        .Select(f => (string)f.GetRawConstantValue()!)
        .ToHashSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>Trimmed text; required and length checked. Null when invalid.</summary>
    public static string? RequiredText(string? value, string field, string label, int maxLength, FieldErrors errors)
    {
        var text = value?.Trim() ?? string.Empty;
        if (text.Length == 0)
        {
            errors.Add(field, PhoneNumberRules.Required(label));
            return null;
        }

        if (text.Length > maxLength)
        {
            errors.Add(field, PhoneNumberRules.TooLong(maxLength));
            return null;
        }

        return text;
    }

    /// <summary>Trimmed text or null; length checked.</summary>
    public static string? OptionalText(string? value, string field, int maxLength, FieldErrors errors)
    {
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        if (text.Length > maxLength)
        {
            errors.Add(field, PhoneNumberRules.TooLong(maxLength));
        }

        return text;
    }

    /// <summary>Y or N. A missing flag is N: the legacy Add clears the check boxes.</summary>
    public static string Flag(string? value, string field, FieldErrors errors)
    {
        var flag = string.IsNullOrWhiteSpace(value) ? No : value.Trim().ToUpperInvariant();
        if (flag is not (Yes or No))
        {
            errors.Add(field, ErrorMessages.YesNoFlagValidator);
        }

        return flag;
    }

    public static string Format(string message, object value) => string.Format(CultureInfo.CurrentCulture, message, value);

    /// <summary>
    /// Run after the writes and inside their transaction: throws <see cref="SelfLockoutException"/> (so the transaction rolls
    /// back) when the signed-in user would no longer have Update on the screen's legacy menu.
    /// </summary>
    public static async Task EnsureKeepsUpdateAsync(ISecurityStore store, int userId, string menuName, string screen, CancellationToken ct)
    {
        if (!string.Equals(await store.GetFormPermissionAsync(userId, menuName, ct), "U", StringComparison.OrdinalIgnoreCase))
        {
            throw new SelfLockoutException(screen);
        }
    }

    public static Error SelfLockout(string screen)
    {
        var message = Format(ErrorMessages.SecuritySelfLockout, screen);
        return Error.Validation("security.self_lockout", message, new Dictionary<string, string[]> { [string.Empty] = [message] });
    }
}

/// <summary>Rolls back a security change that would take the signed-in user's own Update permission away.</summary>
internal sealed class SelfLockoutException(string screen) : Exception("The change would remove the user's own Update permission on " + screen + ".")
{
    public string Screen { get; } = screen;
}
