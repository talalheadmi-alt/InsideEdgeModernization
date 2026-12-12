using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Persistence;
using Acuative.InsideEdge.Domain.Setup.Employees;
using Acuative.InsideEdge.Domain.Setup.Geography;
using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Acuative.InsideEdge.SharedKernel.Paging;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Queries;

/// <summary>
/// The reads of the Employee Skill Assignment screen (legacy SQL_GET_EMP_SKILLS and SQL_GET_EMP_WO_SKILL), as LINQ
/// queries.
/// </summary>
public sealed class EmployeeSkillQueries(AppDbContext context) : IEmployeeSkillQueries
{
    /// <summary>The most candidates listed.</summary>
    private const int MaxCandidates = 5000;

    /// <summary>The size of emp_type_cd: a longer type filter is cut to it, as the former char(4) parameter was.</summary>
    private const int TypeCodeLength = 4;

    /// <summary>The size of emp_skill_cd: a longer skill filter is cut to it, as the former char(3) parameter was.</summary>
    private const int SkillCodeLength = 3;

    public async Task<PagedResult<EmployeeSkillAssignmentDto>> GetAssignmentsAsync(
        EmployeeSkillFilter filter, int page, int pageSize, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        var typeCode = Cut(filter.EmployeeTypeCode, TypeCodeLength);
        var skillCode = Cut(filter.SkillCode, SkillCodeLength);

        // The skill of each employee, of one skill when a skill is asked for.
        var assignments =
            from assignment in context.Set<EmployeeSkillAssignment>()
            join skill in context.Set<EmpSkillSet>() on assignment.SkillCode equals skill.EmpSkillCd
            join row in Employees(filter, typeCode) on assignment.EmployeeId equals row.Employee.EmployeeId
            select new { assignment, skill, row };
        if (skillCode is not null)
        {
            assignments = assignments.Where(a => a.assignment.SkillCode == skillCode);
        }

        var total = await assignments.CountAsync(ct);
        var items = await assignments
            .OrderBy(a => a.assignment.SkillCode)
            .ThenBy(a => a.row.Employee.EmployeeId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new EmployeeSkillAssignmentDto(
                a.row.Employee.EmployeeId,
                a.row.Employee.LastName.TrimEnd() + ", " + a.row.Employee.FirstName.TrimEnd(),
                a.row.Region!.ZoneDesc.TrimEnd(),
                a.row.Title!.EmpTitleDesc.TrimEnd(),
                typeCode == null ? a.row.FirstTypeCode : null,
                a.row.Employee.City!.TrimEnd(),
                a.row.Employee.State!.TrimEnd(),
                a.row.Employee.Zip!.TrimEnd(),
                a.row.Employee.ConsultantIndicator,
                a.row.Phone,
                a.row.Country!.PhoneMask!.TrimEnd() == "" ? null : a.row.Country.PhoneMask.TrimEnd(),
                a.assignment.SkillCode.TrimEnd(),
                a.skill.EmpSkillDesc.TrimEnd(),
                a.skill.ActiveInd,
                a.assignment.Proficiency,
                a.row.DispatchZone!.DispatchZoneDescription.TrimEnd(),
                a.assignment.StartDate,
                a.assignment.EndDate,
                a.assignment.LastUpdateUserId,
                a.assignment.LastUpdateDt,
                a.assignment.RowVersion))
            .ToListAsync(ct);

        // With a type filter the type column is the filter as asked for.
        return new PagedResult<EmployeeSkillAssignmentDto>(
            typeCode is null ? items : items.Select(i => i with { EmployeeTypeCode = typeCode }).ToList(), page, pageSize, total);
    }

    /// <summary>
    /// At most 5000 active employees of the filter without the skill, by id (legacy SQL_GET_EMP_WO_SKILL); without a
    /// skill, every employee of the filter.
    /// </summary>
    public async Task<IReadOnlyList<SkillCandidateDto>> GetCandidatesAsync(EmployeeSkillFilter filter, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        var typeCode = Cut(filter.EmployeeTypeCode, TypeCodeLength);
        var skillCode = Cut(filter.SkillCode, SkillCodeLength);

        var candidates = Employees(filter, typeCode);
        if (skillCode is not null)
        {
            candidates = candidates.Where(r => !context.Set<EmployeeSkillAssignment>()
                .Any(s => s.EmployeeId == r.Employee.EmployeeId && s.SkillCode == skillCode));
        }

        var items = await candidates
            .OrderBy(r => r.Employee.EmployeeId)
            .Take(MaxCandidates)
            .Select(r => new SkillCandidateDto(
                r.Employee.EmployeeId,
                r.Employee.LastName.TrimEnd() + ", " + r.Employee.FirstName.TrimEnd(),
                r.Region!.ZoneDesc.TrimEnd(),
                r.Title!.EmpTitleDesc.TrimEnd(),
                typeCode == null ? r.FirstTypeCode : null,
                r.Employee.City!.TrimEnd(),
                r.Employee.State!.TrimEnd(),
                r.Employee.Zip!.TrimEnd(),
                r.Employee.ConsultantIndicator,
                r.Phone,
                r.Country!.PhoneMask!.TrimEnd() == "" ? null : r.Country.PhoneMask.TrimEnd(),
                r.DispatchZone!.DispatchZoneDescription.TrimEnd()))
            .ToListAsync(ct);

        // With a type filter the type column is the filter as asked for.
        return typeCode is null ? items : items.Select(i => i with { EmployeeTypeCode = typeCode }).ToList();
    }

    public async Task<IReadOnlyList<EmployeeSkillOption>> GetSkillsAsync(CancellationToken ct = default) =>
        await context.Set<EmpSkillSet>()
            .OrderBy(s => s.EmpSkillCd)
            .Select(s => new EmployeeSkillOption(s.EmpSkillCd.TrimEnd(), s.EmpSkillDesc.TrimEnd(), s.ActiveInd))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<int>> GetActiveEmployeeIdsAsync(IReadOnlyCollection<int> employeeIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(employeeIds);
        return employeeIds.Count == 0
            ? []
            : await context.Set<Employee>()
                .Where(e => e.ActiveInd == "Y" && employeeIds.Contains(e.EmployeeId))
                .Select(e => e.EmployeeId)
                .ToListAsync(ct);
    }

    /// <summary>One employee with its first employee type and its region.</summary>
    public Task<EmployeeSearchResult?> FindEmployeeAsync(int employeeId, CancellationToken ct = default) =>
        (from employee in context.Set<Employee>()
         join employeeType in context.Set<EmployeeEmployeeType>() on employee.EmployeeId equals employeeType.EmployeeId into employeeTypes
         from employeeType in employeeTypes.DefaultIfEmpty()
         join type in context.Set<EmpType>() on employeeType!.EmployeeTypeCode equals type.EmpTypeCd into types
         from type in types.DefaultIfEmpty()
         join zone in context.Set<Zone>() on employee.Zone equals (short?)zone.ZoneId into zones
         from zone in zones.DefaultIfEmpty()
         where employee.EmployeeId == employeeId
         orderby employeeType!.EmployeeTypeCode
         select new EmployeeSearchResult(
             employee.EmployeeId,
             employee.LastName.TrimEnd(),
             employee.FirstName.TrimEnd(),
             type!.EmpTypeDesc.TrimEnd(),
             employee.ActiveInd,
             zone!.ZoneDesc.TrimEnd()))
        .FirstOrDefaultAsync(ct);

    private static string? Cut(string? value, int length) => value is { Length: var actual } && actual > length ? value[..length] : value;

    /// <summary>
    /// The active employees of the filter with what the screen shows of them: country, title, region, dispatch zone, the
    /// first primary phone (one row per employee) and the lowest employee type code.
    /// </summary>
    private IQueryable<EmployeeRow> Employees(EmployeeSkillFilter filter, string? typeCode)
    {
        var employees =
            from employee in context.Set<Employee>()
            join country in context.Set<Country>() on employee.Country equals country.CountryCode into countries
            from country in countries.DefaultIfEmpty()
            join title in context.Set<EmpTitle>() on employee.TitleCode equals title.EmpTitleCd into titles
            from title in titles.DefaultIfEmpty()
            join zone in context.Set<Zone>() on employee.Zone equals (short?)zone.ZoneId into zones
            from zone in zones.DefaultIfEmpty()
            join dispatchZone in context.Set<DispatchZone>() on employee.DispatchZone equals (short?)dispatchZone.Zone into dispatchZones
            from dispatchZone in dispatchZones.DefaultIfEmpty()
            where employee.ActiveInd == "Y"
            select new EmployeeRow
            {
                Employee = employee,
                Country = country,
                Title = title,
                Region = zone,
                DispatchZone = dispatchZone,
                Phone = context.Set<EmployeePhone>()
                    .Where(p => p.EmployeeId == employee.EmployeeId && p.TypeCode == "PRI")
                    .OrderBy(p => p.PhoneId)
                    .Select(p => p.Number.TrimEnd())
                    .FirstOrDefault(),
                FirstTypeCode = context.Set<EmployeeEmployeeType>()
                    .Where(t => t.EmployeeId == employee.EmployeeId)
                    .OrderBy(t => t.EmployeeTypeCode)
                    .Select(t => t.EmployeeTypeCode.TrimEnd())
                    .FirstOrDefault()
            };
        if (filter.EmployeeId is int employeeId)
        {
            employees = employees.Where(r => r.Employee.EmployeeId == employeeId);
        }

        if (filter.DispatchZone is int dispatchZoneFilter)
        {
            // dispatch_zone and zone are smallint: a value outside its range matches no employee, as the former int comparison did.
            employees = dispatchZoneFilter is >= short.MinValue and <= short.MaxValue
                ? employees.Where(r => r.Employee.DispatchZone == (short)dispatchZoneFilter)
                : employees.Where(r => false);
        }

        if (filter.Region is int region)
        {
            employees = region is >= short.MinValue and <= short.MaxValue
                ? employees.Where(r => r.Employee.Zone == (short)region)
                : employees.Where(r => false);
        }

        if (typeCode is not null)
        {
            employees = employees.Where(r => context.Set<EmployeeEmployeeType>()
                .Any(t => t.EmployeeId == r.Employee.EmployeeId && t.EmployeeTypeCode == typeCode));
        }

        return employees;
    }

    private sealed class EmployeeRow
    {
        public Employee Employee { get; init; } = null!;

        public Country? Country { get; init; }

        public EmpTitle? Title { get; init; }

        public Zone? Region { get; init; }

        public DispatchZone? DispatchZone { get; init; }

        public string? Phone { get; init; }

        public string? FirstTypeCode { get; init; }
    }
}
