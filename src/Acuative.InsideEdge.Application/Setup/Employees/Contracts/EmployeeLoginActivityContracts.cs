namespace Acuative.InsideEdge.Application.Setup.Employees.Contracts;

/// <summary>The legacy "Activity Type" list (usp_employee_login_activity_ControlValues, flag AT).</summary>
public sealed record LoginActivityTypeOption(string Code, string Description);

/// <summary>Codes of the activity types. The legacy report shows one row per flag set to 'Y' on the activity.</summary>
public static class LoginActivityTypes
{
    public const string All = "ALL";
    public const string ChangedPassword = "CP";
    public const string ForgotPassword = "FP";
    public const string SuccessfulLogin = "SL";
    public const string FailedLogin = "FL";
    public const string ResetPasswordByAdmin = "RP";

    public static IReadOnlyList<LoginActivityTypeOption> Options { get; } =
    [
        new(All, "All"),
        new(ChangedPassword, "Changed Password"),
        new(ForgotPassword, "Forgot Password"),
        new(SuccessfulLogin, "Successful Login"),
        new(FailedLogin, "Failed Login"),
        new(ResetPasswordByAdmin, "Reset Password by Admin"),
    ];
}

/// <summary>
/// One row of the legacy activity grid (usp_employee_login_activity_report): the activity with its readable type.
/// Activity Error is the comment of the activity (for example the reason of a failed login).
/// </summary>
public sealed record LoginActivityRowDto(
    int ActivityId,
    int EmployeeId,
    string? EmployeeName,
    DateTime ActivityDate,
    string? IpAddress,
    string Activity,
    string? ActivityError,
    string? LastUpdateUserName,
    int LastUpdateUserId,
    DateTime LastUpdateDate);

/// <summary>
/// The checked search: dates are whole days (inclusive, null = not limited); null employee means all employees.
/// A search of all employees always has a date range (the service sets the default one).
/// </summary>
public sealed record LoginActivityFilter(int? EmployeeId, string ActivityType, DateTime? StartDate, DateTime? EndDate);

/// <summary>The employee of the legacy "Reset Password" mode grid (usp EMPDETAILS_BYID).</summary>
public sealed record LoginActivityEmployeeDto(
    int EmployeeId,
    string EmployeeName,
    string? EmailAddress,
    string ActiveIndicator,
    DateTime LastUpdateDate,
    int LastUpdateUserId,
    string? LastUpdateUserName);

/// <summary>The password is never returned: only where the temporary password was mailed.</summary>
public sealed record ResetPasswordResultDto(int EmployeeId, string EmailAddress);
