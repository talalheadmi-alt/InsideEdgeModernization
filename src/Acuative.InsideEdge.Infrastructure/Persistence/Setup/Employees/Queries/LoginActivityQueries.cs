using System.Data;
using System.Linq.Expressions;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Acuative.InsideEdge.SharedKernel.Paging;
using Dapper;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Queries;

/// <summary>
/// Queries of the Employee Login Activity screen. The search is the legacy usp_employee_login_activity_report rewritten
/// for paging: the legacy procedure compared dates as mm/dd/yyyy text; these compare datetimes so the range is exact, and
/// only the requested page is joined to the employee names. The reads are LINQ on the tables EF maps; the writes are the
/// legacy procedures.
/// </summary>
public sealed class LoginActivityQueries(IDapperContext dapper, AppDbContext context) : ILoginActivityQueries, ILoginActivityStore
{
    public async Task<PagedResult<LoginActivityRowDto>> SearchAsync(LoginActivityFilter filter, int page, int pageSize, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        var activity = Activity(filter);
        var total = await activity.CountAsync(ct);
        var items = await (
            from x in activity
                .OrderByDescending(x => x.LastLoginDate)
                .ThenByDescending(x => x.ActivityId)
                .ThenBy(x => x.Code)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
            join employee in context.Set<Employee>() on x.EmployeeId equals employee.EmployeeId into employees
            from employee in employees.DefaultIfEmpty()
            join user in context.Set<Employee>() on x.LastUpdateUserId equals user.EmployeeId into users
            from user in users.DefaultIfEmpty()
            orderby x.LastLoginDate descending, x.ActivityId descending, x.Code
            select new LoginActivityRowDto(
                x.ActivityId,
                x.EmployeeId,
                employee == null ? null : employee.LastName.TrimEnd() + ", " + employee.FirstName.TrimEnd(),
                x.LastLoginDate,
                x.IpAddress,
                x.Label,
                x.Comments,
                user == null ? null : user.LastName.TrimEnd() + ", " + user.FirstName.TrimEnd(),
                x.LastUpdateUserId,
                x.LastUpdateDate))
            .ToListAsync(ct);
        return new PagedResult<LoginActivityRowDto>(items, page, pageSize, total);
    }

    public Task<LoginActivityEmployeeDto?> FindEmployeeAsync(int employeeId, CancellationToken ct = default) =>
        context.Set<Employee>()
            .Where(e => e.EmployeeId == employeeId)
            .Select(e => new LoginActivityEmployeeDto(
                e.EmployeeId,
                e.LastName.TrimEnd() + ", " + e.FirstName.TrimEnd(),
                e.Email!.TrimEnd() == "" ? null : e.Email.TrimEnd(),
                e.ActiveInd,
                e.LastUpdateDateTime,
                e.LastUpdateUserId,
                context.Set<Employee>()
                    .Where(u => u.EmployeeId == e.LastUpdateUserId)
                    .Select(u => u.LastName.TrimEnd() + ", " + u.FirstName.TrimEnd())
                    .FirstOrDefault()))
            .FirstOrDefaultAsync(ct);

    public async Task<bool> MarkTodaysPasswordChangeAsResetAsync(int employeeId, int administratorId, CancellationToken ct = default) =>
        (await dapper.QueryAsync<int>(
            "dbo.usp_employee_u_emp_login_activity",
            new { emp_id = employeeId, last_updated_userid = administratorId },
            CommandType.StoredProcedure,
            ct)).Count > 0;

    public async Task AddAdministratorResetAsync(int employeeId, string? ipAddress, int administratorId, string comments, CancellationToken ct = default) =>
        await dapper.ExecuteScalarAsync<int?>(
            "dbo.usp_employee_i_emp_login_activity",
            new
            {
                emp_id = employeeId,
                ip_address = Ansi(ipAddress is { Length: > 50 } ? ipAddress[..50] : ipAddress, 50),
                changed_pw = Ansi("N", 1),
                forgot_pw = Ansi("Y", 1),
                successful_login = Ansi("N", 1),
                web_pw_history = Ansi(null, 100),
                last_updated_userid = administratorId,
                activity_error = Ansi("N", 1),
                reset_pw_by_admin = Ansi("Y", 1),
                comments = Ansi(comments.Length > 500 ? comments[..500] : comments, 500)
            },
            CommandType.StoredProcedure,
            ct);

    /// <summary>
    /// The activity rows of a search: one row per flag that is 'Y' (the legacy unpivot of usp_employee_login_activity_report),
    /// and a 'Failed Login' row for a failed sign in. Dates are compared as datetimes: from the start day, before the day
    /// after the end day. The activity type is cut to 3 characters, like the char(3) parameter of the procedure.
    /// </summary>
    private IQueryable<ActivityRow> Activity(LoginActivityFilter filter)
    {
        var employeeId = filter.EmployeeId;
        var startDate = filter.StartDate?.Date;
        var endExclusive = filter.EndDate?.Date.AddDays(1);
        var activityType = filter.ActivityType is { Length: > 3 } type ? type[..3] : filter.ActivityType;

        var rows = context.Set<LoginActivity>()
            .Where(a => employeeId == null || a.EmployeeId == employeeId)
            .Where(a => startDate == null || a.LastLoginDt >= startDate)
            .Where(a => endExclusive == null || a.LastLoginDt < endExclusive);

        IQueryable<ActivityRow> Flagged(Expression<Func<LoginActivity, bool>> flag, string code, string label) =>
            rows.Where(flag)
                .Where(a => EF.Parameter(activityType) == "ALL" || EF.Parameter(activityType) == code)
                .Select(a => new ActivityRow
                {
                    ActivityId = a.ActivityId,
                    EmployeeId = a.EmployeeId,
                    LastLoginDate = a.LastLoginDt,
                    IpAddress = a.IpAddress,
                    Code = code,
                    Label = label,
                    Comments = a.Comments,
                    LastUpdateUserId = a.LastUpdateUserId,
                    LastUpdateDate = a.LastUpdateDateTime,
                });

        return Flagged(a => a.ChangedPw == "Y", "CP", "Changed Password")
            .Concat(Flagged(a => a.ForgotPw == "Y", "FP", "Forgot Password"))
            .Concat(Flagged(a => a.SuccessfulLogin == "Y", "SL", "Successful Login"))
            .Concat(Flagged(a => a.ResetPasswordByAdmin == "Y", "RP", "Reset Password by Admin"))
            .Concat(Flagged(a => a.ActivityError == "Y" && (a.SuccessfulLogin ?? "N") == "N" && (a.ChangedPw ?? "N") != "Y", "FL", "Failed Login"));
    }

    private static DbString Ansi(string? value, int length) => new() { Value = value, IsAnsi = true, Length = length };

    private sealed class ActivityRow
    {
        public int ActivityId { get; init; }
        public int EmployeeId { get; init; }
        public DateTime LastLoginDate { get; init; }
        public string? IpAddress { get; init; }
        public string Code { get; init; } = string.Empty;
        public string Label { get; init; } = string.Empty;
        public string? Comments { get; init; }
        public int LastUpdateUserId { get; init; }
        public DateTime LastUpdateDate { get; init; }
    }
}
