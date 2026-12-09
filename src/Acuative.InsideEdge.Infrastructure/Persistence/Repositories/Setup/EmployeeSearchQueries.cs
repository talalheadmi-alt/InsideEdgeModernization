using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Dapper;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;

/// <summary>Parameterized read-only SQL of the employee search and combos of the employee screens (legacy EmployeeComponent queries).</summary>
public sealed class EmployeeSearchQueries(IDapperContext dapper) : IEmployeeSearchQueries
{
    private const int MaxSearchRows = 200;

    public Task<IReadOnlyList<EmployeeSearchResult>> SearchByLastNameAsync(string lastNamePrefix, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(lastNamePrefix);

        // LIKE 'prefix%' with the wildcard characters of the text escaped.
        var pattern = lastNamePrefix.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal)
            .Replace("[", "\\[", StringComparison.Ordinal) + "%";

        return dapper.QueryAsync<EmployeeSearchResult>(
            $"SELECT TOP ({MaxSearchRows}) e.[emp_id] AS EmployeeId, RTRIM(e.[emp_last_name]) AS LastName, RTRIM(e.[emp_first_name]) AS FirstName, " +
            "RTRIM(et.[emp_type_desc]) AS EmployeeTypeDescription, e.[active_ind] AS ActiveIndicator, RTRIM(z.[zone_desc]) AS RegionDescription " +
            "FROM [dbo].[employee] e " +
            "LEFT JOIN [dbo].[emp_emp_type] eet ON eet.[emp_id] = e.[emp_id] " +
            "LEFT JOIN [dbo].[emp_type] et ON et.[emp_type_cd] = eet.[emp_type_cd] " +
            "LEFT JOIN [dbo].[zone] z ON z.[zone] = e.[zone] " +
            "WHERE e.[emp_last_name] LIKE @pattern ESCAPE '\\' " +
            "ORDER BY e.[emp_last_name], e.[emp_first_name], e.[emp_id];",
            new { pattern = new DbString { Value = pattern, IsAnsi = true, Length = 70 } },
            ct: ct);
    }

    public Task<IReadOnlyList<EmployeeTypeOption>> GetEmployeeTypesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<EmployeeTypeOption>(
            "SELECT RTRIM([emp_type_cd]) AS Code, RTRIM([emp_type_desc]) AS Description FROM [dbo].[emp_type] WHERE [active_ind] = 'Y' ORDER BY [emp_type_desc];",
            ct: ct);

    public Task<IReadOnlyList<RegionOption>> GetRegionsAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<RegionOption>(
            "SELECT CAST([zone] AS int) AS Region, RTRIM([zone_desc]) AS Description FROM [dbo].[zone] WHERE [active_ind] = 'Y' ORDER BY [zone_desc];",
            ct: ct);

    public Task<IReadOnlyList<DispatchZoneOption>> GetDispatchZonesAsync(CancellationToken ct = default) =>
        dapper.QueryAsync<DispatchZoneOption>(
            "SELECT CAST([dispatch_zone] AS int) AS DispatchZone, RTRIM([dispatch_zone_desc]) AS Description FROM [dbo].[dispatch_zone] WHERE [active_ind] = 'Y' ORDER BY [dispatch_zone_desc];",
            ct: ct);
}
