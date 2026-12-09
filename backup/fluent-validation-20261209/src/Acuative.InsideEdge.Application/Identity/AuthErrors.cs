using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Domain.Identity;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Identity;

public static class AuthErrors
{
    public static readonly Error InvalidCredentials =
        Error.Unauthorized("auth.invalid_credentials", "The user name or password is incorrect.");

    public static readonly Error PasswordExpired =
        Error.Forbidden("auth.password_expired", "Your password has expired. Use \"Forgot password\" to get a temporary password.");

    public static readonly Error PasswordResetRequired =
        Error.Forbidden("auth.password_reset_required", "Your password must be reset. Use \"Forgot password\" to get a temporary password.");

    public static readonly Error DirectoryUnavailable =
        Error.Unavailable("auth.directory_unavailable", "Windows login is not available right now. Try again later or use InsidEdge login.");

    public static readonly Error InvalidRefreshToken =
        Error.Unauthorized("auth.invalid_refresh_token", "Your session has ended. Sign in again.");

    public static readonly Error NotAuthenticated =
        Error.Unauthorized("auth.not_authenticated", "Sign in first.");

    public static readonly Error CurrentPasswordIncorrect =
        ObjectValidator.Field("CurrentPassword", "The current password is incorrect.");

    public static readonly Error PasswordTooWeak =
        ObjectValidator.Field("NewPassword", PasswordComplexityPolicy.Description);

    public static readonly Error PasswordUpdateFailed =
        Error.Failure("auth.password_update_failed", "The password could not be changed.");

    public static Error LockedOut(int minutes) =>
        Error.TooManyRequests("auth.locked_out", $"Too many failed logins. Try again in {minutes} minutes.");

    public static Error PasswordRule(string message) => ObjectValidator.Field("NewPassword", message);
}
