using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.SharedKernel.Paging;
using Dapper;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;

/// <summary>Parameterized read-only SQL of the Employee Skill Assignment screen (legacy SQL_GET_EMP_SKILLS and SQL_GET_EMP_WO_SKILL).</summary>
public sealed class EmployeeSkillQueries(IDapperContext dapper) : IEmployeeSkillQueries
{
    private const int MaxCandidates = 5000;

    /// <summary>The employee columns of both queries; the primary phone is one row, so a skill is never listed twice.</summary>
    private const string EmployeeJoins =
        "LEFT JOIN [dbo].[country] c ON c.[country] = e.[emp_country] " +
        "LEFT JOIN [dbo].[emp_title] et ON et.[emp_title_cd] = e.[emp_title_cd] " +
        "LEFT JOIN [dbo].[zone] z ON z.[zone] = e.[zone] " +
        "LEFT JOIN [dbo].[dispatch_zone] dz ON dz.[dispatch_zone] = e.[dispatch_zone] " +
        "OUTER APPLY (SELECT TOP (1) RTRIM(p.[emp_phone_num]) AS Phone FROM [dbo].[emp_phone_num] p " +
        "WHERE p.[emp_id] = e.[emp_id] AND p.[emp_phone_type_cd] = 'PRI' ORDER BY p.[emp_phone_num_id]) ph ";

    private const string EmployeeFilter =
        "AND e.[active_ind] = 'Y' AND (@employeeId IS NULL OR e.[emp_id] = @employeeId) " +
        "AND (@dispatchZone IS NULL OR e.[dispatch_zone] = @dispatchZone) AND (@region IS NULL OR e.[zone] = @region) " +
        "AND (@typeCode IS NULL OR EXISTS (SELECT 1 FROM [dbo].[emp_emp_type] eet WHERE eet.[emp_id] = e.[emp_id] AND eet.[emp_type_cd] = @typeCode)) ";

    private const string EmployeeColumns =
        "e.[emp_id] AS EmployeeId, RTRIM(e.[emp_last_name]) + ', ' + RTRIM(e.[emp_first_name]) AS EmployeeName, RTRIM(z.[zone_desc]) AS RegionDescription, " +
        "RTRIM(et.[emp_title_desc]) AS TitleDescription, " +
        "COALESCE(@typeCode, (SELECT TOP (1) RTRIM(t.[emp_type_cd]) FROM [dbo].[emp_emp_type] t WHERE t.[emp_id] = e.[emp_id] ORDER BY t.[emp_type_cd])) AS EmployeeTypeCode, " +
        "RTRIM(e.[emp_city]) AS City, RTRIM(e.[emp_state]) AS State, RTRIM(e.[emp_zip]) AS Zip, e.[consultant_ind] AS ConsultantIndicator, " +
        "ph.Phone AS Phone, NULLIF(RTRIM(c.[phone_mask]), '') AS PhoneMask";

    public async Task<PagedResult<EmployeeSkillAssignmentDto>> GetAssignmentsAsync(
        EmployeeSkillFilter filter, int page, int pageSize, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        var from =
            "FROM [dbo].[emp_emp_skill_set] eess INNER JOIN [dbo].[emp_skill_set] ess ON ess.[emp_skill_cd] = eess.[emp_skill_cd] " +
            "INNER JOIN [dbo].[employee] e ON e.[emp_id] = eess.[emp_id] " + EmployeeJoins +
            "WHERE (@skillCode IS NULL OR eess.[emp_skill_cd] = @skillCode) " + EmployeeFilter;

        var parameters = Parameters(filter, (page - 1) * pageSize, pageSize);
        var total = await dapper.ExecuteScalarAsync<int>($"SELECT COUNT(*) {from};", parameters, ct: ct);
        var items = await dapper.QueryAsync<EmployeeSkillAssignmentDto>(
            $"SELECT {EmployeeColumns}, RTRIM(eess.[emp_skill_cd]) AS SkillCode, RTRIM(ess.[emp_skill_desc]) AS SkillDescription, " +
            "ess.[active_ind] AS SkillActiveIndicator, eess.[emp_skill_proficiency] AS Proficiency, RTRIM(dz.[dispatch_zone_desc]) AS DispatchZoneDescription, " +
            "eess.[start_dt] AS StartDate, eess.[end_dt] AS EndDate, eess.[last_update_userid] AS LastUpdateUserId, eess.[last_update_dt] AS LastUpdateDate, " +
            $"eess.[curr_timestamp] AS RowVersion {from} ORDER BY eess.[emp_skill_cd], e.[emp_id] OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY;",
            parameters,
            ct: ct);
        return new PagedResult<EmployeeSkillAssignmentDto>(items, page, pageSize, total);
    }

    public Task<IReadOnlyList<SkillCandidateDto>> GetCandidatesAsync(EmployeeSkillFilter filter, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        return dapper.QueryAsync<SkillCandidateDto>(
            $"SELECT TOP ({MaxCandidates}) {EmployeeColumns}, RTRIM(dz.[dispatch_zone_desc]) AS DispatchZoneDescription FROM [dbo].[employee] e " + EmployeeJoins +
            "WHERE NOT EXISTS (SELECT 1 FROM [dbo].[emp_emp_skill_set] s WHERE s.[emp_id] = e.[emp_id] AND s.[emp_skill_cd] = @skillCode) " +
            EmployeeFilter + "ORDER BY e.[emp_id];",
            Parameters(filter, 0, MaxCandidates),
            ct: ct);
    }

    public Task<IReadOnlyList<EmployeeSkillOption>> GetSkillsAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<EmployeeSkillOption>(
            "SELECT RTRIM([emp_skill_cd]) AS Code, RTRIM([emp_skill_desc]) AS Description, [active_ind] AS ActiveIndicator FROM [dbo].[emp_skill_set] ORDER BY [emp_skill_cd];",
            ct: ct);

    public async Task<IReadOnlyList<int>> GetActiveEmployeeIdsAsync(IReadOnlyCollection<int> employeeIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(employeeIds);
        return employeeIds.Count == 0
            ? []
            : await dapper.QueryAsync<int>("SELECT [emp_id] FROM [dbo].[employee] WHERE [active_ind] = 'Y' AND [emp_id] IN @employeeIds;", new { employeeIds }, ct: ct);
    }

    public async Task<EmployeeSearchResult?> FindEmployeeAsync(int employeeId, CancellationToken ct = default) =>
        (await dapper.QueryAsync<EmployeeSearchResult>(
            "SELECT TOP (1) e.[emp_id] AS EmployeeId, RTRIM(e.[emp_last_name]) AS LastName, RTRIM(e.[emp_first_name]) AS FirstName, " +
            "RTRIM(et.[emp_type_desc]) AS EmployeeTypeDescription, e.[active_ind] AS ActiveIndicator, RTRIM(z.[zone_desc]) AS RegionDescription " +
            "FROM [dbo].[employee] e LEFT JOIN [dbo].[emp_emp_type] eet ON eet.[emp_id] = e.[emp_id] " +
            "LEFT JOIN [dbo].[emp_type] et ON et.[emp_type_cd] = eet.[emp_type_cd] LEFT JOIN [dbo].[zone] z ON z.[zone] = e.[zone] " +
            "WHERE e.[emp_id] = @employeeId ORDER BY eet.[emp_type_cd];",
            new { employeeId },
            ct: ct)).FirstOrDefault();

    private static object Parameters(EmployeeSkillFilter filter, int skip, int take) => new
    {
        employeeId = filter.EmployeeId,
        dispatchZone = filter.DispatchZone,
        region = filter.Region,
        typeCode = new DbString { Value = filter.EmployeeTypeCode, IsAnsi = true, Length = 4 },
        skillCode = new DbString { Value = filter.SkillCode, IsAnsi = true, Length = 3 },
        skip,
        take
    };
}
