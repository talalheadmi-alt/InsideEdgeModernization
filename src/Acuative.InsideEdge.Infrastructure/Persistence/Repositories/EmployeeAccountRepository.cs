using System.Data;
using Dapper;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Identity.Models;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Domain.Common;
using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Rows;
using Microsoft.EntityFrameworkCore;
using LoginActivity = Acuative.InsideEdge.Application.Identity.Models.LoginActivity;
using LoginActivityRow = Acuative.InsideEdge.Infrastructure.Persistence.Tables.LoginActivity;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories;

public sealed class EmployeeAccountRepository(AppDbContext context, IDapperContext dapper, TimeProvider timeProvider) : IEmployeeAccountRepository
{
    private static readonly DateTime NoSuccessfulLogin = new(1900, 1, 1);

    private IQueryable<Employee> ActiveEmployees =>
        context.Set<Employee>().AsNoTracking().Where(e => e.ActiveInd == ActiveFlag.Yes);

    private IQueryable<LoginActivityRow> LoginActivity => context.Set<LoginActivityRow>().AsNoTracking();

    public Task<EmployeeAccount?> FindActiveByIdAsync(int employeeId, CancellationToken ct = default) =>
        FirstAccountAsync(ActiveEmployees.Where(e => e.EmployeeId == employeeId), ct);

    public Task<EmployeeAccount?> FindActiveByLanIdAsync(string lanId, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(lanId);

        var value = lanId.Trim();
        return FirstAccountAsync(ActiveEmployees.Where(e => e.LanId == value), ct);
    }

    public async Task<EmployeeCredentials?> GetCredentialsAsync(int employeeId, CancellationToken ct = default)
    {
        var row = await dapper.QuerySingleOrDefaultAsync<EmployeePasswordRow>(
            "dbo.usp_employee_get_password", new { empID = employeeId }, CommandType.StoredProcedure, ct);

        return row is null
            ? null
            : new EmployeeCredentials(row.emp_id, row.emp_email_addr?.Trim(), row.web_pw, row.temp_pw, row.pw_expire_dt, row.temp_pw_expire_dt);
    }

    public async Task<DateTime> GetDatabaseTimeAsync(CancellationToken ct = default) =>
        await context.Set<Employee>().AsNoTracking().Select(_ => (DateTime?)DateTime.Now).FirstOrDefaultAsync(ct)
        ?? timeProvider.GetLocalNow().DateTime;

    public async Task<bool> UpdatePasswordAsync(
        LegacyPasswordUpdate update, int employeeId, string? newPasswordCipher, PasswordLifetime lifetime, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(lifetime);

        // The procedure concatenates @pwExpire into dynamic SQL, so only known date parts may reach it.
        if (!lifetime.IsValid)
        {
            throw new ArgumentException($"Invalid password lifetime '{lifetime.Value} {lifetime.DatePart}'.", nameof(lifetime));
        }

        var flag = update switch
        {
            LegacyPasswordUpdate.ForgotPassword => "F",
            LegacyPasswordUpdate.Change => "C",
            LegacyPasswordUpdate.ClearTemporary => "O",
            _ => throw new ArgumentOutOfRangeException(nameof(update), update, null)
        };

        var updatedId = await dapper.ExecuteScalarAsync<int?>(
            "dbo.usp_employee_i_u_password",
            new
            {
                updateFlag = Ansi(flag, 1),
                newPW = Ansi(newPasswordCipher, 100),
                empID = employeeId,
                pwExpireDuration = lifetime.Value,
                pwExpire = Ansi(lifetime.DatePart.ToLowerInvariant(), 2)
            },
            CommandType.StoredProcedure,
            ct);

        return updatedId is not null;
    }

    public async Task<string?> CheckPasswordRulesAsync(PasswordRuleCheck check, int employeeId, string? newPasswordCipher, CancellationToken ct = default)
    {
        var flag = check == PasswordRuleCheck.ForgotPassword ? "F" : "C";
        var message = await dapper.ExecuteScalarAsync<string?>(
            "dbo.usp_employee_validate_password",
            new { validateFlag = Ansi(flag, 1), emp_id = employeeId, newPw = Ansi(newPasswordCipher ?? string.Empty, 100) },
            CommandType.StoredProcedure,
            ct);

        return string.IsNullOrWhiteSpace(message) ? null : message.Trim();
    }

    public async Task AddLoginActivityAsync(LoginActivity activity, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(activity);

        await dapper.ExecuteScalarAsync<int?>(
            "dbo.usp_employee_i_emp_login_activity",
            new
            {
                emp_id = activity.EmployeeId,
                ip_address = Ansi(Truncate(activity.IpAddress, 50), 50),
                changed_pw = Ansi(YesNo(activity.ChangedPassword), 1),
                forgot_pw = Ansi(YesNo(activity.ForgotPassword), 1),
                successful_login = Ansi(YesNo(activity.SuccessfulLogin), 1),
                web_pw_history = Ansi(activity.PasswordHistory, 100),
                last_updated_userid = activity.EmployeeId,
                activity_error = Ansi(YesNo(activity.ActivityError), 1),
                reset_pw_by_admin = Ansi(ActiveFlag.No, 1),
                comments = Ansi(Truncate(activity.Comments, 500), 500)
            },
            CommandType.StoredProcedure,
            ct);
    }

    public Task<int> CountRecentFailedLoginsAsync(int employeeId, TimeSpan window, CancellationToken ct = default)
    {
        var minutes = (int)Math.Ceiling(window.TotalMinutes);
        var activity = LoginActivity;

        return activity.CountAsync(
            a => a.EmployeeId == employeeId
                && a.ChangedPw == ActiveFlag.No
                && a.ForgotPw == ActiveFlag.No
                && a.SuccessfulLogin == ActiveFlag.No
                && a.ActivityError == ActiveFlag.Yes
                && a.LastLoginDt >= DateTime.Now.AddMinutes(-minutes)
                && a.LastLoginDt > (activity
                    .Where(s => s.EmployeeId == employeeId && s.SuccessfulLogin == ActiveFlag.Yes)
                    .Max(s => (DateTime?)s.LastLoginDt) ?? NoSuccessfulLogin),
            ct);
    }

    public async Task<LoginHistoryEntry?> GetPreviousLoginAsync(int employeeId, CancellationToken ct = default)
    {
        var row = await LoginActivity
            .Where(a => a.EmployeeId == employeeId
                && a.ChangedPw == ActiveFlag.No
                && a.ForgotPw == ActiveFlag.No
                && a.SuccessfulLogin == ActiveFlag.Yes
                && a.ActivityError == ActiveFlag.No)
            .OrderByDescending(a => a.LastLoginDt)
            .Select(a => new { a.LastLoginDt, a.IpAddress })
            .Skip(1)
            .FirstOrDefaultAsync(ct);

        return row is null ? null : new LoginHistoryEntry(row.LastLoginDt, Clean(row.IpAddress));
    }

    private async Task<EmployeeAccount?> FirstAccountAsync(IQueryable<Employee> employees, CancellationToken ct)
    {
        var groups = context.Set<WfmGroupDepartment>().AsNoTracking();
        var row = await employees
            .OrderBy(e => e.EmployeeId)
            .Select(e => new
            {
                e.EmployeeId,
                e.LanId,
                e.FirstName,
                e.LastName,
                e.DepartmentId,
                e.Email,
                WfmGroupCode = groups.Where(g => g.DepartmentId == e.DepartmentId).Select(g => g.WfmGroupCode).FirstOrDefault()
            })
            .FirstOrDefaultAsync(ct);

        if (row is null)
        {
            return null;
        }

        var first = Capitalize(row.FirstName);
        var last = Capitalize(row.LastName);
        return new EmployeeAccount(
            row.EmployeeId,
            Clean(row.LanId),
            $"{last}, {first}",
            $"{first} {last}",
            Clean(row.DepartmentId),
            Clean(row.WfmGroupCode),
            Clean(row.Email));
    }

    private static string Capitalize(string? name)
    {
        var value = name?.Trim();
        return string.IsNullOrEmpty(value)
            ? string.Empty
            : char.ToUpperInvariant(value[0]) + value[1..].ToLowerInvariant();
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static DbString Ansi(string? value, int length) => new() { Value = value, IsAnsi = true, Length = length };

    private static string YesNo(bool value) => value ? ActiveFlag.Yes : ActiveFlag.No;

    private static string? Truncate(string? value, int length) =>
        value is null || value.Length <= length ? value : value[..length];
}
