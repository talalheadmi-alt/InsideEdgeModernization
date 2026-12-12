using System.Globalization;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Identity.Models;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Interfaces.Notifications;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Persistence;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.Application.Setup.Employees.Services;

/// <summary>
/// Employee Login Activity (legacy Employee\EmpLoginActivity.cs, usp_employee_login_activity_report and the reset
/// password button).
/// Search: by employee (or all employees), activity type and a date range. The legacy report returned every row at once;
/// the table has hundreds of thousands, so the result is paged and a search of all employees defaults to the last
/// <see cref="DefaultDays"/> days and is limited to <see cref="MaxDaysForAllEmployees"/> days.
/// Reset password: the same steps as the legacy button, with the portal's own password services. Today's password change
/// of the employee is marked as reset by an administrator (so the employee may change it again), a temporary password is
/// generated and stored encrypted exactly like Forgot Password, an administrator reset row is added when there was none to
/// mark, and the password is mailed to the employee. The password is not returned, logged or stored in the activity.
/// </summary>
public sealed class EmployeeLoginActivityService(
    IUnitOfWork unitOfWork,
    ILoginActivityQueries queries,
    ILoginActivityStore store,
    IEmployeeSearchQueries employeeSearch,
    IEmployeeAccountRepository accounts,
    IPasswordGenerator passwordGenerator,
    IPasswordCipher passwordCipher,
    IEmailSender emailSender,
    ICurrentUser currentUser,
    IOptions<LoginOptions> options,
    TimeProvider timeProvider,
    ILogger<EmployeeLoginActivityService> logger) : IEmployeeLoginActivityService
{
    public const int DefaultDays = 30;

    public const int MaxDaysForAllEmployees = 366;

    public const int MaxPageSize = 200;

    /// <summary>The comment the legacy screen writes on the administrator reset row.</summary>
    public const string ResetComments = "Reset password by system admin.";

    public async Task<IReadOnlyList<EmployeeSearchResult>> SearchByLastNameAsync(string? lastName, CancellationToken ct = default) =>
        string.IsNullOrWhiteSpace(lastName) ? [] : await employeeSearch.SearchByLastNameAsync(lastName.Trim(), ct);

    public IReadOnlyList<LoginActivityTypeOption> GetActivityTypes() => LoginActivityTypes.Options;

    public async Task<Result<PagedResult<LoginActivityRowDto>>> SearchAsync(
        int? employeeId, string? activityType, DateTime? startDate, DateTime? endDate, int page, int pageSize, CancellationToken ct = default)
    {
        var errors = new FieldErrors();

        if (employeeId is <= 0)
        {
            errors.Add("EmployeeId", ErrorMessages.LoginActivityEmployeeInvalid);
        }

        var type = string.IsNullOrWhiteSpace(activityType) ? LoginActivityTypes.All : activityType.Trim().ToUpperInvariant();
        if (LoginActivityTypes.Options.All(o => o.Code != type))
        {
            errors.Add("ActivityType", ErrorMessages.LookupValueInvalid);
        }

        var start = startDate?.Date;
        var end = endDate?.Date;
        if (start is null && end is not null)
        {
            errors.Add("StartDate", ErrorMessages.LoginActivityStartDateInvalid);
        }
        else if (start is not null && end is null)
        {
            errors.Add("EndDate", ErrorMessages.LoginActivityEndDateInvalid);
        }
        else if (start > end)
        {
            errors.Add("StartDate", ErrorMessages.LoginActivityStartAfterEnd);
        }

        if (errors.HasErrors)
        {
            return errors.ToError()!;
        }

        if (employeeId is null)
        {
            if (start is null || end is null)
            {
                end = timeProvider.GetLocalNow().Date;
                start = end.Value.AddDays(-(DefaultDays - 1));
            }
            else if ((end.Value - start.Value).TotalDays + 1 > MaxDaysForAllEmployees)
            {
                errors.Add("StartDate", string.Format(CultureInfo.CurrentCulture, ErrorMessages.LoginActivityRangeTooLong, MaxDaysForAllEmployees));
                return errors.ToError()!;
            }
        }

        var filter = new LoginActivityFilter(employeeId, type, start, end);
        return await queries.SearchAsync(filter, Math.Max(1, page), Math.Clamp(pageSize, 1, MaxPageSize), ct);
    }

    public async Task<Result<LoginActivityEmployeeDto>> GetEmployeeAsync(int employeeId, CancellationToken ct = default)
    {
        var employee = employeeId > 0 ? await queries.FindEmployeeAsync(employeeId, ct) : null;
        return employee is null
            ? ObjectValidator.Field("EmployeeId", ErrorMessages.PasswordResetEmployeeInvalid)
            : employee;
    }

    public async Task<Result<ResetPasswordResultDto>> ResetPasswordAsync(int employeeId, CancellationToken ct = default)
    {
        if (currentUser.EmployeeId is not { } administratorId)
        {
            return AuthErrors.NotAuthenticated;
        }

        var account = employeeId > 0 ? await accounts.FindActiveByIdAsync(employeeId, ct) : null;
        if (account is null)
        {
            return ObjectValidator.Field("EmployeeId", ErrorMessages.PasswordResetEmployeeInvalid);
        }

        if (string.IsNullOrWhiteSpace(account.Email))
        {
            return ObjectValidator.Field("EmployeeId", ErrorMessages.PasswordResetNoEmail);
        }

        var temporaryPassword = passwordGenerator.GenerateTemporaryPassword();
        var temporaryCipher = passwordCipher.Encrypt(temporaryPassword);
        var lifetime = options.Value.TemporaryPasswordLifetime;

        var updated = false;
        await unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                updated = await accounts.UpdatePasswordAsync(LegacyPasswordUpdate.ForgotPassword, employeeId, temporaryCipher, lifetime, token);
                if (!updated)
                {
                    return;
                }

                // Like the legacy button: mark today's password change as reset by an administrator, or else add the reset row.
                if (!await store.MarkTodaysPasswordChangeAsResetAsync(employeeId, administratorId, token))
                {
                    await store.AddAdministratorResetAsync(employeeId, currentUser.IpAddress, administratorId, ResetComments, token);
                }
            },
            ct: ct);

        if (!updated)
        {
            return ObjectValidator.Field("EmployeeId", ErrorMessages.PasswordResetNoEmail);
        }

        logger.LogInformation("Administrator {AdministratorId} reset the password of employee {EmployeeId}.", administratorId, employeeId);

        try
        {
            await emailSender.SendAsync(TemporaryPasswordEmail.Build(account.Email.Trim(), account.DisplayName, temporaryPassword, lifetime), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The temporary password is saved but could not be delivered; the employee's regular password still works.
            logger.LogError(ex, "The temporary password email for employee {EmployeeId} could not be sent.", employeeId);
            return Error.Unavailable("login_activity.email_failed", ErrorMessages.PasswordResetEmailFailed);
        }

        return new ResetPasswordResultDto(employeeId, account.Email.Trim());
    }
}
