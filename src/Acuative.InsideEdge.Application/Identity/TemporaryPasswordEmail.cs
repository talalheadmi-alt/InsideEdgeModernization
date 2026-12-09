using Acuative.InsideEdge.Application.Interfaces.Notifications;

namespace Acuative.InsideEdge.Application.Identity;

/// <summary>The email that carries a temporary password (forgot password, and a password reset by an administrator).</summary>
public static class TemporaryPasswordEmail
{
    public const string Subject = "InsidEdge temporary password";

    public static EmailMessage Build(string to, string displayName, string temporaryPassword, PasswordLifetime lifetime)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(to);
        ArgumentNullException.ThrowIfNull(lifetime);

        return new EmailMessage(
            to,
            Subject,
            $"Hello {displayName},{Environment.NewLine}{Environment.NewLine}" +
            $"Your temporary InsidEdge password is: {temporaryPassword}{Environment.NewLine}{Environment.NewLine}" +
            $"It expires in {lifetime.Value} {DescribeDatePart(lifetime.DatePart)}. " +
            "You will be asked to choose a new password after you sign in. Your previous password keeps working until then." +
            $"{Environment.NewLine}{Environment.NewLine}If you did not request this, contact your system administrator.");
    }

    private static string DescribeDatePart(string datePart) => datePart.ToLowerInvariant() switch
    {
        "yy" => "year(s)",
        "mm" => "month(s)",
        "ww" => "week(s)",
        "dd" => "day(s)",
        "hh" => "hour(s)",
        _ => "minute(s)"
    };
}
