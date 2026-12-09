using System.Security.Cryptography;
using System.Text;
using Acuative.InsideEdge.Application.Identity.Models;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Domain.Identity;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.Application.Identity;

public sealed class LegacyPasswordVerifier(IPasswordCipher cipher, IOptions<LoginOptions> options)
{
    private readonly LoginOptions _options = options.Value;

    public PasswordCheckResult Check(string typedPassword, EmployeeCredentials credentials, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(typedPassword);
        ArgumentNullException.ThrowIfNull(credentials);

        var current = credentials.WebPassword?.Trim() ?? string.Empty;
        var temporary = credentials.TemporaryPassword?.Trim() ?? string.Empty;

        var matchesCurrent = current.Length > 0 && cipher.Matches(typedPassword, current);
        var matchesTemporary = temporary.Length > 0 && cipher.Matches(typedPassword, temporary);

        // Accounts from before 2014 can still hold the password as plain text in web_pw.
        var currentIsPlainText = current.Length > 0 && FixedTimeEquals(current, typedPassword);

        // Same decision order as the legacy code.
        bool useTemporary;
        if (temporary.Length > 0 && currentIsPlainText && matchesTemporary)
        {
            useTemporary = true; // migrated account: plain-text regular password, encrypted temporary copy
        }
        else if (matchesCurrent)
        {
            useTemporary = false;
        }
        else if (matchesTemporary)
        {
            useTemporary = true;
        }
        else
        {
            useTemporary = !(current.Length > 0 && credentials.PasswordExpiresAt is null);
        }

        if (useTemporary && temporary.Length > 0)
        {
            if (!matchesTemporary)
            {
                return PasswordCheckResult.Failed;
            }

            var temporaryStatus = PasswordExpiryPolicy.Evaluate(
                PasswordKind.Temporary, credentials.TemporaryPasswordExpiresAt, now, _options.TemporaryPasswordPromptDays);
            return new PasswordCheckResult(true, temporaryStatus, ClearTemporaryPassword: false);
        }

        if (!matchesCurrent)
        {
            // Legacy "NE": the stored password is still plain text; the user must reset it.
            return credentials.PasswordExpiresAt is null && currentIsPlainText
                ? new PasswordCheckResult(true, new PasswordStatus(PasswordState.ResetRequired, PasswordKind.Regular, null, 0), false)
                : PasswordCheckResult.Failed;
        }

        var status = PasswordExpiryPolicy.Evaluate(
            PasswordKind.Regular, credentials.PasswordExpiresAt, now, _options.RegularPasswordPromptDays);

        // The user remembered the regular password, so a pending temporary password is cleared (legacy flag 'O').
        return new PasswordCheckResult(true, status, ClearTemporaryPassword: temporary.Length > 0);
    }

    private static bool FixedTimeEquals(string left, string right) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(left), Encoding.UTF8.GetBytes(right));
}
