using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Persistence;
using Acuative.InsideEdge.Domain.Setup.Employees;
using Acuative.InsideEdge.Domain.Setup.Geography;
using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Queries;

/// <summary>The employee search and combos of the employee screens (legacy EmployeeComponent queries), as LINQ queries.</summary>
public sealed class EmployeeSearchQueries(AppDbContext context) : IEmployeeSearchQueries
{
    /// <summary>The most rows a search returns.</summary>
    private const int MaxResults = 200;

    /// <summary>The longest LIKE pattern: a longer one is cut to it, as the former varchar(70) parameter was.</summary>
    private const int PatternLength = 70;

    /// <summary>
    /// At most 200 employees whose last name starts with the prefix, with their employee type and region: an employee
    /// with several types is one row per type.
    /// </summary>
    public async Task<IReadOnlyList<EmployeeSearchResult>> SearchByLastNameAsync(string lastNamePrefix, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(lastNamePrefix);

        // LIKE 'prefix%' with the wildcard characters of the text escaped.
        var pattern = lastNamePrefix.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal)
            .Replace("[", "\\[", StringComparison.Ordinal) + "%";
        if (pattern.Length > PatternLength)
        {
            pattern = pattern[..PatternLength];
        }

        return await (
            from employee in context.Set<Employee>()
            join employeeType in context.Set<EmployeeEmployeeType>() on employee.EmployeeId equals employeeType.EmployeeId into employeeTypes
            from employeeType in employeeTypes.DefaultIfEmpty()
            join type in context.Set<EmpType>() on employeeType!.EmployeeTypeCode equals type.EmpTypeCd into types
            from type in types.DefaultIfEmpty()
            join zone in context.Set<Zone>() on employee.Zone equals (short?)zone.ZoneId into zones
            from zone in zones.DefaultIfEmpty()
            where EF.Functions.Like(employee.LastName, pattern, "\\")
            orderby employee.LastName, employee.FirstName, employee.EmployeeId
            select new EmployeeSearchResult(
                employee.EmployeeId,
                employee.LastName.TrimEnd(),
                employee.FirstName.TrimEnd(),
                type!.EmpTypeDesc.TrimEnd(),
                employee.ActiveInd,
                zone!.ZoneDesc.TrimEnd()))
            .Take(MaxResults)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<EmployeeTypeOption>> GetEmployeeTypesAsync(CancellationToken ct = default) =>
        await context.Set<EmpType>()
            .Where(t => t.ActiveInd == "Y")
            .OrderBy(t => t.EmpTypeDesc)
            .Select(t => new EmployeeTypeOption(t.EmpTypeCd.TrimEnd(), t.EmpTypeDesc.TrimEnd()))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<RegionOption>> GetRegionsAsync(CancellationToken ct = default) =>
        await context.Set<Zone>()
            .Where(z => z.ActiveInd == "Y")
            .OrderBy(z => z.ZoneDesc)
            .Select(z => new RegionOption(z.ZoneId, z.ZoneDesc.TrimEnd()))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<DispatchZoneOption>> GetDispatchZonesAsync(CancellationToken ct = default) =>
        await context.Set<DispatchZone>()
            .Where(z => z.ActiveIndicator == "Y")
            .OrderBy(z => z.DispatchZoneDescription)
            .Select(z => new DispatchZoneOption(z.Zone, z.DispatchZoneDescription.TrimEnd()))
            .ToListAsync(ct);
}
