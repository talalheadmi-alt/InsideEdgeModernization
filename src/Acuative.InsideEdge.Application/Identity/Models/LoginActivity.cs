namespace Acuative.InsideEdge.Application.Identity.Models;

public sealed record LoginActivity(
    int EmployeeId,
    string? IpAddress,
    bool ChangedPassword,
    bool ForgotPassword,
    bool SuccessfulLogin,
    string PasswordHistory,
    bool ActivityError,
    string Comments)
{
    public const string InvalidCredentialsComment = "Invalid Employee ID and Password";
    public const string WrongCurrentPasswordComment = "Entered old password did not match with system.";

    public static LoginActivity LoginSucceeded(int employeeId, string? ip) =>
        new(employeeId, ip, false, false, true, string.Empty, false, string.Empty);

    public static LoginActivity LoginFailed(int employeeId, string? ip) =>
        new(employeeId, ip, false, false, false, string.Empty, true, InvalidCredentialsComment);

    public static LoginActivity PasswordChanged(int employeeId, string? ip, string newPasswordCipher) =>
        new(employeeId, ip, true, false, false, newPasswordCipher, false, string.Empty);

    public static LoginActivity PasswordChangeFailed(int employeeId, string? ip, string reason) =>
        new(employeeId, ip, true, false, false, string.Empty, true, reason);

    public static LoginActivity ForgotPasswordRequested(int employeeId, string? ip) =>
        new(employeeId, ip, false, true, false, string.Empty, false, string.Empty);
}
