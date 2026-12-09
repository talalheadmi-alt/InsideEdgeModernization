using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.SharedKernel.Paging;
using Dapper;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;

/// <summary>Parameterized read-only SQL of the Employee Phone Numbers screen (legacy SQL_GET_ALL_EMP_BY_TYPE_ZONE, STR_EMPPHONE_SQL and lookups).</summary>
public sealed class EmployeePhoneQueries(IDapperContext dapper) : IEmployeePhoneQueries
{
    private const string EmployeeColumns =
        "e.[emp_id] AS EmployeeId, RTRIM(e.[emp_last_name]) AS LastName, RTRIM(e.[emp_first_name]) AS FirstName, RTRIM(e.[emp_city]) AS City, " +
        "RTRIM(e.[emp_state]) AS State, RTRIM(e.[emp_zip]) AS Zip, RTRIM(e.[emp_country]) AS Country, RTRIM(e.[office_cd]) AS OfficeCode, " +
        "CAST(e.[zone] AS int) AS Region, e.[consultant_ind] AS ConsultantIndicator, e.[active_ind] AS ActiveIndicator, " +
        "NULLIF(RTRIM(c.[phone_mask]), '') AS PhoneMask, NULLIF(RTRIM(c.[us_territory_ind]), '') AS UsTerritoryIndicator";

    private const string PhoneSelect =
        "SELECT ep.[emp_phone_num_id] AS PhoneId, ep.[emp_id] AS EmployeeId, RTRIM(ept.[emp_phone_type_cd]) AS TypeCode, " +
        "RTRIM(ept.[emp_phone_type_desc]) AS TypeDescription, RTRIM(ep.[emp_phone_num]) AS Number, NULLIF(RTRIM(ep.[emp_phone_ext]), '') AS Extension, " +
        "ep.[carrier_id] AS CarrierId, RTRIM(c.[carrier_name]) AS CarrierName, CAST(ep.[priority] AS int) AS Priority, " +
        "ep.[last_update_userid] AS LastUpdateUserId, ep.[last_update_dt] AS LastUpdateDate, ep.[curr_timestamp] AS RowVersion " +
        "FROM [dbo].[emp_phone_num] ep " +
        "INNER JOIN [dbo].[emp_phone_type] ept ON ept.[emp_phone_type_cd] = ep.[emp_phone_type_cd] " +
        "LEFT JOIN [dbo].[carrier] c ON c.[carrier_id] = ep.[carrier_id] ";

    public async Task<PagedResult<EmployeePhoneEmployeeDto>> GetEmployeesAsync(
        EmployeePhoneEmployeeFilter filter, int page, int pageSize, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        // Like the legacy query: employees with an employee type and a country; the type filter looks at any of the employee's types.
        const string from =
            "FROM [dbo].[employee] e INNER JOIN [dbo].[country] c ON c.[country] = e.[emp_country] " +
            "WHERE (@employeeId IS NULL OR e.[emp_id] = @employeeId) AND (@region IS NULL OR e.[zone] = @region) " +
            "AND (@activeOnly = 0 OR e.[active_ind] = 'Y') " +
            "AND EXISTS (SELECT 1 FROM [dbo].[emp_emp_type] eet INNER JOIN [dbo].[emp_type] et ON et.[emp_type_cd] = eet.[emp_type_cd] " +
            "WHERE eet.[emp_id] = e.[emp_id] AND (@typeCode IS NULL OR eet.[emp_type_cd] = @typeCode)) ";

        var parameters = new
        {
            employeeId = filter.EmployeeId,
            region = filter.Region,
            activeOnly = filter.ActiveOnly ? 1 : 0,
            typeCode = new DbString { Value = filter.EmployeeTypeCode, IsAnsi = true, Length = 4 },
            skip = (page - 1) * pageSize,
            take = pageSize
        };

        var total = await dapper.ExecuteScalarAsync<int>($"SELECT COUNT(*) {from};", parameters, ct: ct);
        var rows = await dapper.QueryAsync<EmployeeRow>(
            $"SELECT {EmployeeColumns} {from} ORDER BY e.[emp_last_name], e.[emp_first_name], e.[emp_id] OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY;",
            parameters,
            ct: ct);

        var types = await GetTypeDescriptionsAsync(rows.Select(r => r.EmployeeId).ToList(), ct);
        var items = rows.Select(r => r.ToDto(types.GetValueOrDefault(r.EmployeeId) ?? string.Empty)).ToList();
        return new PagedResult<EmployeePhoneEmployeeDto>(items, page, pageSize, total);
    }

    public async Task<EmployeePhoneEmployeeDto?> FindEmployeeAsync(int employeeId, CancellationToken ct = default)
    {
        var row = (await dapper.QueryAsync<EmployeeRow>(
            $"SELECT {EmployeeColumns} FROM [dbo].[employee] e LEFT JOIN [dbo].[country] c ON c.[country] = e.[emp_country] WHERE e.[emp_id] = @employeeId;",
            new { employeeId },
            ct: ct)).FirstOrDefault();
        if (row is null)
        {
            return null;
        }

        var types = await GetTypeDescriptionsAsync([employeeId], ct);
        return row.ToDto(types.GetValueOrDefault(employeeId) ?? string.Empty);
    }

    public Task<IReadOnlyList<EmployeePhoneDto>> GetPhonesAsync(int employeeId, CancellationToken ct = default) =>
        dapper.QueryAsync<EmployeePhoneDto>(
            PhoneSelect + "WHERE ep.[emp_id] = @employeeId ORDER BY ISNULL(ep.[priority], 255), ept.[emp_phone_type_desc];",
            new { employeeId },
            ct: ct);

    public async Task<EmployeePhoneDto?> FindPhoneAsync(int phoneId, CancellationToken ct = default) =>
        (await dapper.QueryAsync<EmployeePhoneDto>(PhoneSelect + "WHERE ep.[emp_phone_num_id] = @phoneId;", new { phoneId }, ct: ct)).FirstOrDefault();

    public Task<IReadOnlyList<EmployeePhoneTypeOption>> GetPhoneTypesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<EmployeePhoneTypeOption>(
            "SELECT RTRIM([emp_phone_type_cd]) AS Code, RTRIM([emp_phone_type_desc]) AS Description FROM [dbo].[emp_phone_type] WHERE [active_ind] = 'Y' ORDER BY [emp_phone_type_desc];",
            ct: ct);

    public Task<IReadOnlyList<PhoneCarrierOption>> GetCarriersAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<PhoneCarrierOption>(
            "SELECT [carrier_id] AS CarrierId, RTRIM([carrier_name]) AS CarrierName, NULLIF(RTRIM([text_msg_addr]), '') AS TextMessageAddress FROM [dbo].[carrier] ORDER BY [carrier_name];",
            ct: ct);

    public async Task<bool> HasPhoneOfTypeAsync(int employeeId, string typeCode, int? excludePhoneId, CancellationToken ct = default) =>
        await dapper.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM [dbo].[emp_phone_num] WHERE [emp_id] = @employeeId AND [emp_phone_type_cd] = @typeCode " +
            "AND (@excludePhoneId IS NULL OR [emp_phone_num_id] <> @excludePhoneId);",
            new { employeeId, typeCode = new DbString { Value = typeCode, IsAnsi = true, Length = 3 }, excludePhoneId },
            ct: ct) > 0;

    private async Task<Dictionary<int, string>> GetTypeDescriptionsAsync(IReadOnlyCollection<int> employeeIds, CancellationToken ct)
    {
        if (employeeIds.Count == 0)
        {
            return [];
        }

        var rows = await dapper.QueryAsync<TypeRow>(
            "SELECT eet.[emp_id] AS EmployeeId, RTRIM(et.[emp_type_desc]) AS Description FROM [dbo].[emp_emp_type] eet " +
            "INNER JOIN [dbo].[emp_type] et ON et.[emp_type_cd] = eet.[emp_type_cd] WHERE eet.[emp_id] IN @employeeIds ORDER BY et.[emp_type_desc];",
            new { employeeIds },
            ct: ct);
        return rows.GroupBy(r => r.EmployeeId).ToDictionary(g => g.Key, g => string.Join(", ", g.Select(r => r.Description)));
    }

    private sealed class TypeRow
    {
        public int EmployeeId { get; set; }

        public string Description { get; set; } = string.Empty;
    }

    private sealed class EmployeeRow
    {
        public int EmployeeId { get; set; }

        public string LastName { get; set; } = string.Empty;

        public string FirstName { get; set; } = string.Empty;

        public string? City { get; set; }

        public string? State { get; set; }

        public string? Zip { get; set; }

        public string? Country { get; set; }

        public string? OfficeCode { get; set; }

        public int? Region { get; set; }

        public string ConsultantIndicator { get; set; } = string.Empty;

        public string ActiveIndicator { get; set; } = string.Empty;

        public string? PhoneMask { get; set; }

        public string? UsTerritoryIndicator { get; set; }

        public EmployeePhoneEmployeeDto ToDto(string employeeTypes) => new(
            EmployeeId, LastName, FirstName, City, State, Zip, Country, OfficeCode, Region, ConsultantIndicator, ActiveIndicator,
            employeeTypes, PhoneMask, UsTerritoryIndicator);
    }
}
