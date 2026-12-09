using System.Data;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.SharedKernel.Paging;
using Dapper;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;

/// <summary>
/// SQL of the Employee Login Activity screen. The search is the legacy usp_employee_login_activity_report rewritten for
/// paging: the legacy procedure compared dates as mm/dd/yyyy text; these compare datetimes so the range is exact, and
/// only the requested page is joined to the employee names.
/// </summary>
public sealed class LoginActivityQueries(IDapperContext dapper) : ILoginActivityQueries, ILoginActivityStore
{
    /// <summary>One row per flag that is 'Y' (the legacy unpivot), and a 'Failed Login' row for a failed sign in.</summary>
    private const string ActivityCte =
        "WITH activity AS (" +
        "SELECT a.[activity_id], a.[emp_id], a.[last_login_dt], a.[ip_address], v.[code], v.[label], a.[comments], a.[last_update_userid], a.[last_update_dt] " +
        "FROM [dbo].[emp_login_activity] a CROSS APPLY (VALUES " +
        "('CP', 'Changed Password', CASE WHEN a.[changed_pw] = 'Y' THEN 1 ELSE 0 END), " +
        "('FP', 'Forgot Password', CASE WHEN a.[forgot_pw] = 'Y' THEN 1 ELSE 0 END), " +
        "('SL', 'Successful Login', CASE WHEN a.[successful_login] = 'Y' THEN 1 ELSE 0 END), " +
        "('RP', 'Reset Password by Admin', CASE WHEN a.[reset_pw_by_admin] = 'Y' THEN 1 ELSE 0 END), " +
        "('FL', 'Failed Login', CASE WHEN a.[activity_error] = 'Y' AND ISNULL(a.[successful_login], 'N') = 'N' AND ISNULL(a.[changed_pw], 'N') <> 'Y' THEN 1 ELSE 0 END)" +
        ") v ([code], [label], [hit]) " +
        "WHERE v.[hit] = 1 AND (@employeeId IS NULL OR a.[emp_id] = @employeeId) " +
        "AND (@startDate IS NULL OR a.[last_login_dt] >= @startDate) AND (@endExclusive IS NULL OR a.[last_login_dt] < @endExclusive) " +
        "AND (@activityType = 'ALL' OR v.[code] = @activityType)) ";

    private const string PageOrder = "ORDER BY [last_login_dt] DESC, [activity_id] DESC, [code]";

    public async Task<PagedResult<LoginActivityRowDto>> SearchAsync(LoginActivityFilter filter, int page, int pageSize, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        var parameters = new
        {
            employeeId = filter.EmployeeId,
            startDate = filter.StartDate?.Date,
            endExclusive = filter.EndDate?.Date.AddDays(1),
            activityType = new DbString { Value = filter.ActivityType, IsAnsi = true, Length = 3 },
            skip = (page - 1) * pageSize,
            take = pageSize
        };

        var total = await dapper.ExecuteScalarAsync<int>(ActivityCte + "SELECT COUNT(*) FROM activity;", parameters, ct: ct);
        var items = await dapper.QueryAsync<LoginActivityRowDto>(
            ActivityCte +
            "SELECT x.[activity_id] AS ActivityId, x.[emp_id] AS EmployeeId, RTRIM(e.[emp_last_name]) + ', ' + RTRIM(e.[emp_first_name]) AS EmployeeName, " +
            "x.[last_login_dt] AS ActivityDate, x.[ip_address] AS IpAddress, x.[label] AS Activity, x.[comments] AS ActivityError, " +
            "RTRIM(u.[emp_last_name]) + ', ' + RTRIM(u.[emp_first_name]) AS LastUpdateUserName, x.[last_update_userid] AS LastUpdateUserId, x.[last_update_dt] AS LastUpdateDate " +
            $"FROM (SELECT * FROM activity {PageOrder} OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY) x " +
            "LEFT JOIN [dbo].[employee] e ON e.[emp_id] = x.[emp_id] LEFT JOIN [dbo].[employee] u ON u.[emp_id] = x.[last_update_userid] " +
            "ORDER BY x.[last_login_dt] DESC, x.[activity_id] DESC, x.[code];",
            parameters,
            ct: ct);
        return new PagedResult<LoginActivityRowDto>(items, page, pageSize, total);
    }

    public async Task<LoginActivityEmployeeDto?> FindEmployeeAsync(int employeeId, CancellationToken ct = default) =>
        (await dapper.QueryAsync<LoginActivityEmployeeDto>(
            "SELECT e.[emp_id] AS EmployeeId, RTRIM(e.[emp_last_name]) + ', ' + RTRIM(e.[emp_first_name]) AS EmployeeName, " +
            "NULLIF(RTRIM(e.[emp_email_addr]), '') AS EmailAddress, e.[active_ind] AS ActiveIndicator, e.[last_update_dt] AS LastUpdateDate, " +
            "e.[last_update_userid] AS LastUpdateUserId, " +
            "(SELECT RTRIM(u.[emp_last_name]) + ', ' + RTRIM(u.[emp_first_name]) FROM [dbo].[employee] u WHERE u.[emp_id] = e.[last_update_userid]) AS LastUpdateUserName " +
            "FROM [dbo].[employee] e WHERE e.[emp_id] = @employeeId;",
            new { employeeId },
            ct: ct)).FirstOrDefault();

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

    private static DbString Ansi(string? value, int length) => new() { Value = value, IsAnsi = true, Length = length };
}
