using System.Data;
using System.Globalization;
using Acuative.InsideEdge.Application.Common.Exceptions;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.SharedKernel.Paging;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;

/// <summary>
/// Parameterized SQL of the Employees screen over the legacy employee tables (shared with the running WinForms
/// application; no schema change). The search is legacy Employee_Search.sql, the form STR_EMP_DETAIL_SQL without the
/// password and SSN columns, the history Employee_GetHistory.sql. The save calls usp_employee_i_u_employee_profile like
/// the legacy screen, so the employee, emp_emp_type, warehouse and emp_chg rows are those of WinForms; the credit card
/// writes are the statements of usp_employee_i_u_emp_credit with curr_timestamp checks.
/// </summary>
public sealed class EmployeeQueries(IDapperContext dapper) : IEmployeeQueries, IEmployeeStore
{
    private const string SaveProcedure = "dbo.usp_employee_i_u_employee_profile";

    /// <summary>The employee type of the employee (emp_emp_type allows several; the legacy screen shows the first).</summary>
    private const string TypeApply =
        "OUTER APPLY (SELECT TOP (1) x.[emp_type_cd] FROM [dbo].[emp_emp_type] x WHERE x.[emp_id] = e.[emp_id] ORDER BY x.[emp_type_cd]) t ";

    /// <summary>The warehouse of the employee (not a depot when there are several).</summary>
    private const string WarehouseApply =
        "OUTER APPLY (SELECT TOP (1) w0.[whse_id] FROM [dbo].[warehouse] w0 WHERE w0.[emp_id] = e.[emp_id] " +
        "ORDER BY CASE WHEN w0.[depot_ind] = 'Y' THEN 1 ELSE 0 END, w0.[whse_id]) w ";

    private const string SearchWhere =
        "WHERE (@employeeId IS NULL OR e.[emp_id] = @employeeId) " +
        "AND (@lastName IS NULL OR e.[emp_last_name] LIKE @lastName ESCAPE '\\') " +
        "AND (@firstName IS NULL OR e.[emp_first_name] LIKE @firstName ESCAPE '\\') " +
        "AND (@lanId IS NULL OR e.[emp_lan_id] LIKE @lanId ESCAPE '\\') " +
        "AND (@activeOnly = 0 OR e.[active_ind] = 'Y') ";

    /// <summary>Some employment type descriptions end with a line break.</summary>
    private const string EmploymentDescription = "RTRIM(REPLACE(REPLACE({0}.[emp_employment_type_desc], CHAR(13), ''), CHAR(10), ''))";

    private static readonly Dictionary<string, string> SortColumns = new(StringComparer.OrdinalIgnoreCase)
    {
        ["employeeId"] = "e.[emp_id]",
        ["lastName"] = "e.[emp_last_name]",
        ["firstName"] = "e.[emp_first_name]",
        ["employeeTypeDescription"] = "et.[emp_type_desc]",
        ["employmentTypeDescription"] = "emt.[emp_employment_type_desc]",
        ["departmentDescription"] = "d.[dept_desc]",
        ["titleDescription"] = "ti.[emp_title_desc]",
        ["officeDescription"] = "o.[office_desc]",
        ["city"] = "e.[emp_city]",
        ["state"] = "e.[emp_state]",
        ["lanId"] = "e.[emp_lan_id]",
        ["email"] = "e.[emp_email_addr]",
        ["activeIndicator"] = "e.[active_ind]",
        ["hireDate"] = "e.[hire_dt]",
        ["termDate"] = "e.[term_dt]",
    };

    // ---- Search and form ----

    public async Task<PagedResult<EmployeeListItemDto>> SearchAsync(
        EmployeeListFilter filter, string? sortBy, bool descending, int page, int pageSize, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        var parameters = new
        {
            employeeId = filter.EmployeeId,
            lastName = Prefix(filter.LastName, 30),
            firstName = Prefix(filter.FirstName, 30),
            lanId = Prefix(filter.LanId, 50),
            activeOnly = filter.ActiveOnly ? 1 : 0,
            skip = (page - 1) * pageSize,
            take = pageSize
        };

        var direction = descending ? "DESC" : "ASC";
        var order = sortBy is not null && SortColumns.TryGetValue(sortBy, out var column)
            ? $"{column} {direction}, e.[emp_id]"
            : "e.[emp_last_name], e.[emp_first_name], e.[emp_id]";

        var total = await dapper.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM [dbo].[employee] e {SearchWhere};", parameters, ct: ct);
        var items = await dapper.QueryAsync<EmployeeListItemDto>(
            "SELECT e.[emp_id] AS EmployeeId, RTRIM(e.[emp_last_name]) AS LastName, RTRIM(e.[emp_first_name]) AS FirstName, " +
            "RTRIM(t.[emp_type_cd]) AS EmployeeTypeCode, RTRIM(et.[emp_type_desc]) AS EmployeeTypeDescription, " +
            string.Format(CultureInfo.InvariantCulture, EmploymentDescription, "emt") + " AS EmploymentTypeDescription, " +
            "RTRIM(d.[dept_desc]) AS DepartmentDescription, RTRIM(ti.[emp_title_desc]) AS TitleDescription, RTRIM(o.[office_desc]) AS OfficeDescription, " +
            "RTRIM(e.[emp_city]) AS City, RTRIM(e.[emp_state]) AS State, RTRIM(e.[emp_country]) AS Country, RTRIM(e.[emp_lan_id]) AS LanId, " +
            "RTRIM(e.[emp_email_addr]) AS Email, e.[active_ind] AS ActiveIndicator, e.[consultant_ind] AS ConsultantIndicator, " +
            "e.[hire_dt] AS HireDate, e.[term_dt] AS TermDate, " +
            "CASE WHEN r.[emp_id] IS NULL THEN NULL ELSE RTRIM(r.[emp_last_name]) + ', ' + RTRIM(r.[emp_first_name]) END AS ReportsToName, " +
            "w.[whse_id] AS WarehouseId " +
            "FROM [dbo].[employee] e " + TypeApply +
            "LEFT JOIN [dbo].[emp_type] et ON et.[emp_type_cd] = t.[emp_type_cd] " +
            "LEFT JOIN [dbo].[emp_employment_type] emt ON emt.[emp_employment_type_cd] = e.[emp_employment_type_cd] " +
            "LEFT JOIN [dbo].[department] d ON d.[dept_id] = e.[dept_id] " +
            "LEFT JOIN [dbo].[emp_title] ti ON ti.[emp_title_cd] = e.[emp_title_cd] " +
            "LEFT JOIN [dbo].[office] o ON o.[office_cd] = e.[office_cd] " +
            "LEFT JOIN [dbo].[employee] r ON r.[emp_id] = e.[reports_to] " + WarehouseApply +
            SearchWhere + $"ORDER BY {order} OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY;",
            parameters,
            ct: ct);
        return new PagedResult<EmployeeListItemDto>(items, page, pageSize, total);
    }

    public async Task<EmployeeDto?> FindAsync(int employeeId, CancellationToken ct = default) =>
        (await dapper.QueryAsync<EmployeeDto>(
            "SELECT e.[emp_id] AS EmployeeId, RTRIM(e.[emp_last_name]) AS LastName, RTRIM(e.[emp_first_name]) AS FirstName, " +
            "RTRIM(t.[emp_type_cd]) AS EmployeeTypeCode, RTRIM(et.[emp_type_desc]) AS EmployeeTypeDescription, " +
            "RTRIM(e.[emp_employment_type_cd]) AS EmploymentTypeCode, " +
            string.Format(CultureInfo.InvariantCulture, EmploymentDescription, "emt") + " AS EmploymentTypeDescription, " +
            "RTRIM(e.[emp_title_cd]) AS TitleCode, RTRIM(ti.[emp_title_desc]) AS TitleDescription, " +
            "RTRIM(e.[dept_id]) AS DepartmentId, RTRIM(d.[dept_desc]) AS DepartmentDescription, " +
            "e.[reports_to] AS ReportsTo, " +
            "CASE WHEN r.[emp_id] IS NULL THEN NULL ELSE RTRIM(r.[emp_last_name]) + ', ' + RTRIM(r.[emp_first_name]) END AS ReportsToName, " +
            "RTRIM(e.[office_cd]) AS OfficeCode, RTRIM(o.[office_desc]) AS OfficeDescription, " +
            "CAST(e.[zone] AS int) AS Region, CAST(e.[dispatch_zone] AS int) AS DispatchZone, " +
            "RTRIM(e.[company]) AS Company, RTRIM(e.[emp_addr_1]) AS Address1, RTRIM(e.[emp_addr_2]) AS Address2, RTRIM(e.[emp_city]) AS City, " +
            "RTRIM(e.[emp_state]) AS State, RTRIM(e.[emp_zip]) AS Zip, RTRIM(e.[emp_country]) AS Country, " +
            "RTRIM(e.[emp_email_addr]) AS Email, RTRIM(e.[payroll_email_addr]) AS PayrollEmail, RTRIM(e.[emp_lan_id]) AS LanId, " +
            "RTRIM(e.[payroll_id_num]) AS PayrollId, e.[hire_dt] AS HireDate, e.[term_dt] AS TermDate, " +
            "e.[active_ind] AS ActiveIndicator, e.[consultant_ind] AS ConsultantIndicator, e.[ship_to_hold_loc_ind] AS ShipToHoldIndicator, " +
            "e.[emp_360_valid_ind] AS ArsValidIndicator, e.[comments] AS Comments, " +
            "RTRIM(e.[gps_source_cd]) AS GpsSourceCode, RTRIM(g.[source_desc]) AS GpsSourceDescription, " +
            "e.[truck_id] AS TruckId, CAST(tr.[assigned_truck_num] AS int) AS AssignedTruckNumber, tr.[active_ind] AS TruckActiveIndicator, " +
            "tr.[gps_enabled] AS TruckGpsEnabled, w.[whse_id] AS WarehouseId, " +
            "e.[last_update_userid] AS LastUpdateUserId, e.[last_update_dt] AS LastUpdateDate, " +
            "(SELECT CONVERT(varchar(11), u.[emp_id]) + ' - ' + RTRIM(u.[emp_last_name]) + ', ' + RTRIM(u.[emp_first_name]) " +
            "FROM [dbo].[employee] u WHERE u.[emp_id] = e.[last_update_userid]) AS LastUpdateUserName, " +
            "e.[curr_timestamp] AS RowVersion " +
            "FROM [dbo].[employee] e " + TypeApply +
            "LEFT JOIN [dbo].[emp_type] et ON et.[emp_type_cd] = t.[emp_type_cd] " +
            "LEFT JOIN [dbo].[emp_employment_type] emt ON emt.[emp_employment_type_cd] = e.[emp_employment_type_cd] " +
            "LEFT JOIN [dbo].[emp_title] ti ON ti.[emp_title_cd] = e.[emp_title_cd] " +
            "LEFT JOIN [dbo].[department] d ON d.[dept_id] = e.[dept_id] " +
            "LEFT JOIN [dbo].[office] o ON o.[office_cd] = e.[office_cd] " +
            "LEFT JOIN [dbo].[gps_source] g ON g.[gps_source_cd] = e.[gps_source_cd] " +
            "LEFT JOIN [dbo].[v_trucks] tr ON tr.[truck_id] = e.[truck_id] " +
            "LEFT JOIN [dbo].[employee] r ON r.[emp_id] = e.[reports_to] " + WarehouseApply +
            "WHERE e.[emp_id] = @employeeId;",
            new { employeeId },
            ct: ct)).FirstOrDefault();

    public async Task<bool> ExistsAsync(int employeeId, CancellationToken ct = default) =>
        await dapper.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM [dbo].[employee] WHERE [emp_id] = @employeeId;", new { employeeId }, ct: ct) > 0;

    public async Task<bool> NameExistsAsync(string lastName, string firstName, CancellationToken ct = default) =>
        await dapper.ExecuteScalarAsync<int?>(
            "SELECT TOP (1) 1 FROM [dbo].[employee] WHERE [emp_last_name] = @lastName AND [emp_first_name] = @firstName;",
            new { lastName = Ansi(lastName, 30), firstName = Ansi(firstName, 30) },
            ct: ct) is not null;

    public async Task<EmployeeReportsToOption?> FindLanIdConflictAsync(int employeeId, string lanId, CancellationToken ct = default) =>
        (await dapper.QueryAsync<EmployeeReportsToOption>(
            "SELECT TOP (1) e.[emp_id] AS EmployeeId, RTRIM(e.[emp_last_name]) + ', ' + RTRIM(e.[emp_first_name]) AS Name, " +
            "CAST(NULL AS varchar(35)) AS EmployeeTypeDescription FROM [dbo].[employee] e " +
            "WHERE e.[emp_id] <> @employeeId AND e.[emp_lan_id] = @lanId AND e.[active_ind] = 'Y' ORDER BY e.[emp_id];",
            new { employeeId, lanId = Ansi(lanId, 50) },
            ct: ct)).FirstOrDefault();

    public Task<IReadOnlyList<EmployeeHistoryDto>> GetHistoryAsync(int employeeId, CancellationToken ct = default) =>
        dapper.QueryAsync<EmployeeHistoryDto>(
            "SELECT c.[emp_id] AS EmployeeId, c.[last_changed_dt] AS LastChangedDate, " +
            "RTRIM(etOld.[emp_type_desc]) AS OldEmployeeType, RTRIM(etNew.[emp_type_desc]) AS NewEmployeeType, RTRIM(r.[reason_desc]) AS Reason, " +
            "c.[old_hire_dt] AS OldHireDate, c.[new_hire_dt] AS NewHireDate, c.[old_term_dt] AS OldTermDate, c.[new_term_dt] AS NewTermDate, " +
            "c.[old_consultant_ind] AS OldConsultantIndicator, c.[new_consultant_ind] AS NewConsultantIndicator, " +
            "ISNULL(CONVERT(varchar(11), lu.[emp_id]) + ' - ' + RTRIM(lu.[emp_last_name]) + ', ' + RTRIM(lu.[emp_first_name]), " +
            "CONVERT(varchar(11), c.[last_update_userid])) AS LastUpdateUserName, " +
            "c.[last_update_dt] AS LastUpdateDate, RTRIM(c.[comments]) AS Comments, " +
            string.Format(CultureInfo.InvariantCulture, EmploymentDescription, "eetOld") + " AS OldEmploymentType, " +
            string.Format(CultureInfo.InvariantCulture, EmploymentDescription, "eetNew") + " AS NewEmploymentType, " +
            "c.[old_active_ind] AS OldActiveIndicator, c.[new_active_ind] AS NewActiveIndicator " +
            "FROM [dbo].[emp_chg] c " +
            "LEFT JOIN [dbo].[reason_cd] r ON r.[reason_cd] = c.[reason_cd] AND r.[reason_cd_type] = c.[reason_cd_type] " +
            "LEFT JOIN [dbo].[emp_type] etOld ON etOld.[emp_type_cd] = c.[old_emp_type_cd] " +
            "LEFT JOIN [dbo].[emp_type] etNew ON etNew.[emp_type_cd] = c.[new_emp_type_cd] " +
            "LEFT JOIN [dbo].[emp_employment_type] eetOld ON eetOld.[emp_employment_type_cd] = c.[old_emp_employment_type_cd] " +
            "LEFT JOIN [dbo].[emp_employment_type] eetNew ON eetNew.[emp_employment_type_cd] = c.[new_emp_employment_type_cd] " +
            "LEFT JOIN [dbo].[employee] lu ON lu.[emp_id] = c.[last_update_userid] " +
            "WHERE c.[emp_id] = @employeeId ORDER BY c.[last_changed_dt], c.[last_update_dt];",
            new { employeeId },
            ct: ct);

    // ---- Lookups ----

    public Task<IReadOnlyList<EmployeeTypeLookup>> GetEmployeeTypesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<EmployeeTypeLookup>(
            "SELECT RTRIM([emp_type_cd]) AS Code, RTRIM([emp_type_desc]) AS Description, ISNULL(RTRIM([zone_req_ind]), 'N') AS ZoneRequiredIndicator, " +
            "ISNULL(RTRIM([dispatch_zone_req_ind]), 'N') AS DispatchZoneRequiredIndicator FROM [dbo].[emp_type] WHERE [active_ind] = 'Y' ORDER BY [emp_type_cd];",
            ct: ct);

    public Task<IReadOnlyList<EmploymentTypeLookup>> GetEmploymentTypesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<EmploymentTypeLookup>(
            "SELECT RTRIM(t.[emp_employment_type_cd]) AS Code, " + string.Format(CultureInfo.InvariantCulture, EmploymentDescription, "t") + " AS Description, " +
            "ISNULL(RTRIM(t.[consultant_ind]), 'N') AS ConsultantIndicator, RTRIM(t.[employment_type_ind]) AS EmploymentTypeIndicator, " +
            "ISNULL(RTRIM(t.[payroll_email_ind]), 'N') AS PayrollEmailIndicator FROM [dbo].[emp_employment_type] t " +
            "WHERE t.[active_ind] = 'Y' ORDER BY t.[emp_employment_type_desc];",
            ct: ct);

    public Task<IReadOnlyList<EmployeeCodeOption>> GetTitlesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<EmployeeCodeOption>(
            "SELECT RTRIM([emp_title_cd]) AS Code, RTRIM([emp_title_desc]) AS Description FROM [dbo].[emp_title] WHERE [active_ind] = 'Y' ORDER BY [emp_title_desc], [emp_title_cd];",
            ct: ct);

    public Task<IReadOnlyList<EmployeeCodeOption>> GetDepartmentsAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<EmployeeCodeOption>(
            "SELECT RTRIM([dept_id]) AS Code, RTRIM([dept_desc]) AS Description FROM [dbo].[department] WHERE [active_ind] = 'Y' ORDER BY [dept_desc], [dept_id];",
            ct: ct);

    public Task<IReadOnlyList<EmployeeCodeOption>> GetOfficesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<EmployeeCodeOption>(
            "SELECT RTRIM([office_cd]) AS Code, RTRIM([office_desc]) AS Description FROM [dbo].[office] WHERE [active_ind] = 'Y' ORDER BY [office_desc];",
            ct: ct);

    public Task<IReadOnlyList<EmployeeCodeOption>> GetGpsSourcesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<EmployeeCodeOption>(
            "SELECT RTRIM([gps_source_cd]) AS Code, RTRIM([source_desc]) AS Description FROM [dbo].[gps_source] WHERE [active_ind] = 'Y' ORDER BY [gui_sequence];",
            ct: ct);

    public Task<IReadOnlyList<EmployeeReasonOption>> GetReasonCodesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<EmployeeReasonOption>(
            "SELECT RTRIM([reason_cd]) AS Code, RTRIM([reason_desc]) AS Description, ISNULL(RTRIM([comments_req_ind]), 'N') AS CommentsRequiredIndicator " +
            "FROM [dbo].[reason_cd] WHERE [reason_cd_type] = 'EMP' AND [active_ind] = 'Y' ORDER BY [reason_cd];",
            ct: ct);

    public Task<IReadOnlyList<EmployeeReportsToOption>> SearchReportsToAsync(
        int? employeeId, string? lastNamePrefix, string? firstNamePrefix, int take, CancellationToken ct = default) =>
        dapper.QueryAsync<EmployeeReportsToOption>(
            "SELECT TOP (@take) e.[emp_id] AS EmployeeId, RTRIM(e.[emp_last_name]) + ', ' + RTRIM(e.[emp_first_name]) AS Name, " +
            "RTRIM(et.[emp_type_desc]) AS EmployeeTypeDescription FROM [dbo].[employee] e " +
            "CROSS APPLY (SELECT TOP (1) x.[emp_type_cd] FROM [dbo].[emp_emp_type] x WHERE x.[emp_id] = e.[emp_id] ORDER BY x.[emp_type_cd]) t " +
            "LEFT JOIN [dbo].[emp_type] et ON et.[emp_type_cd] = t.[emp_type_cd] " +
            "WHERE e.[active_ind] = 'Y' AND (@employeeId IS NULL OR e.[emp_id] = @employeeId) " +
            "AND (@lastName IS NULL OR e.[emp_last_name] LIKE @lastName ESCAPE '\\') " +
            "AND (@firstName IS NULL OR e.[emp_first_name] LIKE @firstName ESCAPE '\\') " +
            "ORDER BY e.[emp_last_name], e.[emp_first_name], e.[emp_id];",
            new { take = Math.Clamp(take, 1, 200), employeeId, lastName = Prefix(lastNamePrefix, 30), firstName = Prefix(firstNamePrefix, 30) },
            ct: ct);

    // ---- Skill Codes and Credit Cards tabs ----

    public Task<IReadOnlyList<EmployeeSkillDto>> GetSkillsAsync(int employeeId, CancellationToken ct = default) =>
        dapper.QueryAsync<EmployeeSkillDto>(
            "SELECT RTRIM(s.[emp_skill_cd]) AS SkillCode, RTRIM(ss.[emp_skill_desc]) AS SkillDescription, ss.[active_ind] AS SkillActiveIndicator, " +
            "ISNULL(s.[emp_skill_proficiency], 1.0) AS Proficiency, s.[last_update_userid] AS LastUpdateUserId, s.[last_update_dt] AS LastUpdateDate, " +
            "s.[curr_timestamp] AS RowVersion FROM [dbo].[emp_emp_skill_set] s " +
            "INNER JOIN [dbo].[emp_skill_set] ss ON ss.[emp_skill_cd] = s.[emp_skill_cd] WHERE s.[emp_id] = @employeeId ORDER BY s.[emp_skill_cd];",
            new { employeeId },
            ct: ct);

    public Task<IReadOnlyList<EmployeeCreditCardDto>> GetCreditCardsAsync(int employeeId, CancellationToken ct = default) =>
        dapper.QueryAsync<EmployeeCreditCardDto>(
            "SELECT RTRIM(c.[credit_card_type_cd]) AS CreditCardTypeCode, RTRIM(cc.[credit_card_desc]) AS CreditCardDescription, " +
            "RTRIM(c.[credit_card_num]) AS CreditCardNumber, c.[expire_dt] AS ExpireDate, c.[last_update_userid] AS LastUpdateUserId, " +
            "c.[last_update_dt] AS LastUpdateDate, c.[curr_timestamp] AS RowVersion FROM [dbo].[emp_credit] c " +
            "INNER JOIN [dbo].[corp_credit_cards] cc ON cc.[credit_card_type_cd] = c.[credit_card_type_cd] " +
            "WHERE c.[emp_id] = @employeeId ORDER BY c.[credit_card_type_cd], c.[credit_card_num];",
            new { employeeId },
            ct: ct);

    public Task<IReadOnlyList<EmployeeCodeOption>> GetCreditCardTypesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<EmployeeCodeOption>(
            "SELECT RTRIM([credit_card_type_cd]) AS Code, RTRIM([credit_card_desc]) AS Description FROM [dbo].[corp_credit_cards] " +
            "WHERE [active_ind] = 'Y' ORDER BY [credit_card_desc];",
            ct: ct);

    // ---- Writes ----

    public Task<EmployeeSaveOutcome> SaveAsync(EmployeeSaveValues values, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            ArgumentNullException.ThrowIfNull(values);
            var isAdd = values.EmployeeId is null;

            // The procedure sets comm_payable_ind on every update (default N); the commission flag of the Employee Sales
            // Quota screen is kept instead of being reset.
            var commissionPayable = isAdd
                ? "N"
                : await dapper.ExecuteScalarAsync<string?>(
                    "SELECT [comm_payable_ind] FROM [dbo].[employee] WHERE [emp_id] = @employeeId;", new { employeeId = values.EmployeeId }, ct: ct) ?? "N";

            var parameters = new DynamicParameters();
            parameters.Add("emp_id", values.EmployeeId ?? 0);
            parameters.Add("dept_id", Ansi(values.DepartmentId, 6));
            parameters.Add("emp_title_cd", Ansi(values.TitleCode, 5));
            parameters.Add("active_ind", Ansi(values.ActiveIndicator, 1));
            parameters.Add("emp_last_name", Ansi(values.LastName, 30));
            parameters.Add("emp_first_name", Ansi(values.FirstName, 30));
            parameters.Add("emp_addr_1", Ansi(values.Address1, 100));
            parameters.Add("emp_addr_2", Ansi(values.Address2, 100));
            parameters.Add("emp_city", Ansi(values.City, 35));
            parameters.Add("emp_state", Ansi(values.State, 3));
            parameters.Add("emp_zip", Ansi(values.Zip, 9));
            parameters.Add("emp_country", Ansi(values.Country, 3));
            parameters.Add("comments", Ansi(values.Comments, 255));
            parameters.Add("emp_hire_dt", Ansi(SqlDate(values.HireDate), 30));
            parameters.Add("emp_term_dt", Ansi(SqlDate(values.TermDate), 30));
            parameters.Add("office_cd", Ansi(values.OfficeCode, 3));
            parameters.Add("company", Ansi(values.Company, 35));
            parameters.Add("zone", values.Region is { } region ? (short)region : (short?)null, DbType.Int16);
            parameters.Add("payroll_id_num", Ansi(values.PayrollId, 35));
            parameters.Add("reports_to", Ansi(values.ReportsTo?.ToString(CultureInfo.InvariantCulture), 10));
            parameters.Add("emp_email_addr", Ansi(values.Email, 50));
            parameters.Add("consultant_ind", Ansi(values.ConsultantIndicator, 1));
            parameters.Add("comm_payable_ind", Ansi(commissionPayable.Trim(), 1));
            parameters.Add("last_update_userid", userId);
            parameters.Add("isAdd", Ansi(isAdd ? "Y" : "N", 1));
            parameters.Add("emp_type_code", Ansi(values.EmployeeTypeCode, 4));
            parameters.Add("whse_id", values.WarehouseId ?? 0);
            parameters.Add("curr_timestamp", values.RowVersion, DbType.Binary, size: 8);
            parameters.Add("ship_to_hold_loc_ind", Ansi(values.ShipToHoldIndicator, 1));
            parameters.Add("reason_cd", Ansi(values.ReasonCode, 8));
            parameters.Add("reason_cd_type", Ansi(values.ReasonCode is null ? null : "EMP", 3));
            parameters.Add("reason_comment", Ansi(values.ReasonComments, 255));
            parameters.Add("emp_LAN_ID", Ansi(values.LanId, 50));
            parameters.Add("gps_source_cd", Ansi(values.GpsSourceCode, 2));
            parameters.Add("emp_employment_type_cd", Ansi(values.EmploymentTypeCode, 3));
            parameters.Add("gps_enabled", values.GpsEnabled, DbType.Boolean);
            parameters.Add("sp_Message", dbType: DbType.AnsiString, direction: ParameterDirection.Output, size: 5000);
            parameters.Add("dispatch_zone", values.DispatchZone is { } zone ? (short)zone : (short?)null, DbType.Int16);
            parameters.Add("payroll_email_addr", Ansi(values.PayrollEmail, 50));

            await dapper.ExecuteAsync(SaveProcedure, parameters, CommandType.StoredProcedure, ct);
            return isAdd ? ParseNewEmployee(parameters.Get<string?>("sp_Message")) : new EmployeeSaveOutcome(values.EmployeeId!.Value, values.WarehouseId);
        });

    public Task InsertCreditCardAsync(int employeeId, EmployeeCreditCardValues values, int userId, CancellationToken ct = default) =>
        Translate(() => dapper.ExecuteAsync(
            "INSERT INTO [dbo].[emp_credit] ([credit_card_type_cd], [credit_card_num], [emp_id], [expire_dt], [last_update_userid], [last_update_dt]) " +
            "VALUES (@typeCode, @number, @employeeId, @expireDate, @userId, GETDATE());",
            CardParameters(employeeId, values, userId),
            ct: ct));

    public Task UpdateCreditCardAsync(int employeeId, EmployeeCreditCardValues values, byte[] rowVersion, int userId, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var parameters = CardParameters(employeeId, values, userId);
            parameters.Add("rowVersion", rowVersion, DbType.Binary, size: 8);
            var updated = await dapper.ExecuteAsync(
                "UPDATE [dbo].[emp_credit] SET [expire_dt] = @expireDate, [last_update_userid] = @userId, [last_update_dt] = GETDATE() " +
                "WHERE [emp_id] = @employeeId AND [credit_card_type_cd] = @typeCode AND [credit_card_num] = @number AND [curr_timestamp] = @rowVersion;",
                parameters,
                ct: ct);
            return updated > 0 ? updated : throw new ConcurrencyConflictException("The credit card was changed or deleted since it was read.");
        });

    public Task DeleteCreditCardAsync(int employeeId, string typeCode, byte[] rowVersion, CancellationToken ct = default) =>
        Translate(async () =>
        {
            var parameters = new DynamicParameters(new { employeeId });
            parameters.Add("typeCode", Ansi(typeCode, 10));
            parameters.Add("rowVersion", rowVersion, DbType.Binary, size: 8);
            var deleted = await dapper.ExecuteAsync(
                "DELETE FROM [dbo].[emp_credit] WHERE [emp_id] = @employeeId AND [credit_card_type_cd] = @typeCode AND [curr_timestamp] = @rowVersion;",
                parameters,
                ct: ct);
            return deleted > 0 ? deleted : throw new ConcurrencyConflictException("The credit card was changed or deleted since it was read.");
        });

    /// <summary>
    /// The message of a new employee ends with "&lt;{emp_id}&lt;{whse_id}" (legacy SaveEmployee splits it on '&lt;').
    /// </summary>
    public static EmployeeSaveOutcome ParseNewEmployee(string? message)
    {
        var parts = (message ?? string.Empty).Split('<');
        if (parts.Length >= 2 && int.TryParse(parts[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var employeeId) && employeeId > 0)
        {
            int? warehouseId = parts.Length >= 3 && int.TryParse(parts[2].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var warehouse) ? warehouse : null;
            return new EmployeeSaveOutcome(employeeId, warehouseId);
        }

        throw new InvalidOperationException("usp_employee_i_u_employee_profile did not return the id of the new employee.");
    }

    /// <summary>"yyyyMMdd HH:mm", a varchar date the procedure converts to smalldatetime whatever the server's date format.</summary>
    public static string? SqlDate(DateTime? value) =>
        value?.ToString("yyyyMMdd HH:mm", CultureInfo.InvariantCulture);

    private static DynamicParameters CardParameters(int employeeId, EmployeeCreditCardValues values, int userId)
    {
        var parameters = new DynamicParameters();
        parameters.Add("employeeId", employeeId);
        parameters.Add("typeCode", Ansi(values.TypeCode, 10));
        parameters.Add("number", Ansi(values.Number, 15));
        parameters.Add("expireDate", values.ExpireDate.Date, DbType.DateTime);
        parameters.Add("userId", userId);
        return parameters;
    }

    /// <summary>LIKE 'text%' with the wildcard characters of the text escaped; null when there is no text.</summary>
    private static DbString? Prefix(string? text, int length)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var escaped = text.Trim()
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal)
            .Replace("[", "\\[", StringComparison.Ordinal);
        return Ansi(escaped + "%", Math.Max(length * 2 + 1, escaped.Length + 1));
    }

    private static DbString Ansi(string? value, int length) => new() { Value = value, IsAnsi = true, Length = length };

    /// <summary>SQL errors as the application's exceptions (duplicate key, foreign key, legacy concurrency error 50010).</summary>
    private static async Task<T> Translate<T>(Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (SqlException ex) when (Is(ex, 2601, 2627))
        {
            throw new DuplicateKeyException("A row with the same key already exists.", ex);
        }
        catch (SqlException ex) when (Is(ex, 547))
        {
            throw new ReferenceConstraintException("A foreign key rejected the change.", ex);
        }
        catch (SqlException ex) when (ex.Message.Contains("50010", StringComparison.Ordinal))
        {
            throw new ConcurrencyConflictException("The employee was changed since it was read.", ex);
        }
    }

    private static bool Is(SqlException exception, params int[] numbers) =>
        numbers.Contains(exception.Number)
        || numbers.Any(n => exception.Message.StartsWith(n.ToString(CultureInfo.InvariantCulture) + ":", StringComparison.Ordinal));
}
