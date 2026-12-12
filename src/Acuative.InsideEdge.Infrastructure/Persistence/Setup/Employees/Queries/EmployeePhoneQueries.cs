using System.Linq.Expressions;
using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Persistence;
using Acuative.InsideEdge.Domain.Setup.Employees;
using Acuative.InsideEdge.Domain.Setup.Geography;
using Acuative.InsideEdge.Domain.Setup.Telecom;
using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Acuative.InsideEdge.SharedKernel.Paging;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Queries;

/// <summary>
/// The reads of the Employee Phone Numbers screen (legacy SQL_GET_ALL_EMP_BY_TYPE_ZONE, STR_EMPPHONE_SQL and lookups),
/// as LINQ queries.
/// </summary>
public sealed class EmployeePhoneQueries(AppDbContext context) : IEmployeePhoneQueries
{
    /// <summary>The size of emp_type_cd: a longer type filter is cut to it, as the former char(4) parameter was.</summary>
    private const int TypeCodeLength = 4;

    public async Task<PagedResult<EmployeePhoneEmployeeDto>> GetEmployeesAsync(
        EmployeePhoneEmployeeFilter filter, int page, int pageSize, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        var typeCode = filter.EmployeeTypeCode is { Length: > TypeCodeLength } code ? code[..TypeCodeLength] : filter.EmployeeTypeCode;

        // Employees with an employee type and a country; the type filter looks at any of the employee's types.
        var employees =
            from employee in context.Set<Employee>()
            join country in context.Set<Country>() on employee.Country equals country.CountryCode
            where (from employeeType in context.Set<EmployeeEmployeeType>()
                   join type in context.Set<EmpType>() on employeeType.EmployeeTypeCode equals type.EmpTypeCd
                   where employeeType.EmployeeId == employee.EmployeeId && (typeCode == null || employeeType.EmployeeTypeCode == typeCode)
                   select employeeType).Any()
            select new EmployeeRow { Employee = employee, Country = country };
        if (filter.EmployeeId is int employeeId)
        {
            employees = employees.Where(r => r.Employee.EmployeeId == employeeId);
        }

        if (filter.Region is int region)
        {
            // zone is smallint: a region outside its range matches no employee, as the former int comparison did.
            employees = region is >= short.MinValue and <= short.MaxValue
                ? employees.Where(r => r.Employee.Zone == (short)region)
                : employees.Where(r => false);
        }

        if (filter.ActiveOnly)
        {
            employees = employees.Where(r => r.Employee.ActiveInd == "Y");
        }

        var total = await employees.CountAsync(ct);
        var rows = await employees
            .OrderBy(r => r.Employee.LastName)
            .ThenBy(r => r.Employee.FirstName)
            .ThenBy(r => r.Employee.EmployeeId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(ToEmployeeDto)
            .ToListAsync(ct);

        var types = await GetTypeDescriptionsAsync(rows.Select(r => r.EmployeeId).ToList(), ct);
        var items = rows.Select(r => r with { EmployeeTypes = types.GetValueOrDefault(r.EmployeeId) ?? string.Empty }).ToList();
        return new PagedResult<EmployeePhoneEmployeeDto>(items, page, pageSize, total);
    }

    public async Task<EmployeePhoneEmployeeDto?> FindEmployeeAsync(int employeeId, CancellationToken ct = default)
    {
        // One employee, with or without a country.
        var row = await (
            from employee in context.Set<Employee>()
            join country in context.Set<Country>() on employee.Country equals country.CountryCode into countries
            from country in countries.DefaultIfEmpty()
            where employee.EmployeeId == employeeId
            select new EmployeeRow { Employee = employee, Country = country })
            .Select(ToEmployeeDto)
            .FirstOrDefaultAsync(ct);
        if (row is null)
        {
            return null;
        }

        var types = await GetTypeDescriptionsAsync([employeeId], ct);
        return row with { EmployeeTypes = types.GetValueOrDefault(employeeId) ?? string.Empty };
    }

    /// <summary>The phone numbers of an employee, by priority (none last) and type (legacy STR_EMPPHONE_SQL).</summary>
    public async Task<IReadOnlyList<EmployeePhoneDto>> GetPhonesAsync(int employeeId, CancellationToken ct = default) =>
        await PhoneRows()
            .Where(r => r.Phone.EmployeeId == employeeId)
            .OrderBy(r => r.Phone.Priority ?? 255)
            .ThenBy(r => r.Type.EmpPhoneTypeDesc)
            .Select(ToPhoneDto)
            .ToListAsync(ct);

    public Task<EmployeePhoneDto?> FindPhoneAsync(int phoneId, CancellationToken ct = default) =>
        PhoneRows().Where(r => r.Phone.PhoneId == phoneId).Select(ToPhoneDto).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<EmployeePhoneTypeOption>> GetPhoneTypesAsync(CancellationToken ct = default) =>
        await context.Set<EmpPhoneType>()
            .Where(t => t.ActiveInd == "Y")
            .OrderBy(t => t.EmpPhoneTypeDesc)
            .Select(t => new EmployeePhoneTypeOption(t.EmpPhoneTypeCd.TrimEnd(), t.EmpPhoneTypeDesc.TrimEnd()))
            .ToListAsync(ct);

    /// <summary>Every carrier by name; a blank text message address reads as null.</summary>
    public async Task<IReadOnlyList<PhoneCarrierOption>> GetCarriersAsync(CancellationToken ct = default) =>
        await context.Set<Carrier>()
            .OrderBy(c => c.CarrierName)
            .Select(c => new PhoneCarrierOption(
                c.CarrierId,
                c.CarrierName.TrimEnd(),
                c.TextMsgAddr!.TrimEnd() == "" ? null : c.TextMsgAddr.TrimEnd()))
            .ToListAsync(ct);

    public Task<bool> HasPhoneOfTypeAsync(int employeeId, string typeCode, int? excludePhoneId, CancellationToken ct = default) =>
        context.Set<EmployeePhone>().AnyAsync(
            p => p.EmployeeId == employeeId && p.TypeCode == typeCode && (excludePhoneId == null || p.PhoneId != excludePhoneId),
            ct);

    /// <summary>A phone number as the screen shows it: trimmed, a blank extension as null.</summary>
    private static readonly Expression<Func<PhoneRow, EmployeePhoneDto>> ToPhoneDto = r => new EmployeePhoneDto(
        r.Phone.PhoneId,
        r.Phone.EmployeeId,
        r.Type.EmpPhoneTypeCd.TrimEnd(),
        r.Type.EmpPhoneTypeDesc.TrimEnd(),
        r.Phone.Number.TrimEnd(),
        r.Phone.Extension!.TrimEnd() == "" ? null : r.Phone.Extension.TrimEnd(),
        r.Phone.CarrierId,
        r.Carrier!.CarrierName.TrimEnd(),
        r.Phone.Priority,
        r.Phone.LastUpdateUserId,
        r.Phone.LastUpdateDt,
        r.Phone.RowVersion);

    /// <summary>The phone numbers with their type (an unknown type hides the number) and their carrier, if any.</summary>
    private IQueryable<PhoneRow> PhoneRows() =>
        from phone in context.Set<EmployeePhone>()
        join type in context.Set<EmpPhoneType>() on phone.TypeCode equals type.EmpPhoneTypeCd
        join carrier in context.Set<Carrier>() on phone.CarrierId equals (int?)carrier.CarrierId into carriers
        from carrier in carriers.DefaultIfEmpty()
        select new PhoneRow { Phone = phone, Type = type, Carrier = carrier };

    /// <summary>
    /// An employee as the screen shows it: trimmed, a blank phone mask or US territory flag as null. The employee types
    /// are filled in afterwards.
    /// </summary>
    private static readonly Expression<Func<EmployeeRow, EmployeePhoneEmployeeDto>> ToEmployeeDto = r => new EmployeePhoneEmployeeDto(
        r.Employee.EmployeeId,
        r.Employee.LastName.TrimEnd(),
        r.Employee.FirstName.TrimEnd(),
        r.Employee.City!.TrimEnd(),
        r.Employee.State!.TrimEnd(),
        r.Employee.Zip!.TrimEnd(),
        r.Employee.Country!.TrimEnd(),
        r.Employee.OfficeCode!.TrimEnd(),
        (int?)r.Employee.Zone,
        r.Employee.ConsultantIndicator,
        r.Employee.ActiveInd,
        string.Empty,
        r.Country!.PhoneMask!.TrimEnd() == "" ? null : r.Country.PhoneMask.TrimEnd(),
        r.Country!.UsTerritoryInd!.TrimEnd() == "" ? null : r.Country.UsTerritoryInd.TrimEnd());

    /// <summary>The employee type descriptions of some employees, joined with ", " in description order.</summary>
    private async Task<Dictionary<int, string>> GetTypeDescriptionsAsync(IReadOnlyCollection<int> employeeIds, CancellationToken ct)
    {
        if (employeeIds.Count == 0)
        {
            return [];
        }

        var rows = await (
            from employeeType in context.Set<EmployeeEmployeeType>()
            join type in context.Set<EmpType>() on employeeType.EmployeeTypeCode equals type.EmpTypeCd
            where employeeIds.Contains(employeeType.EmployeeId)
            orderby type.EmpTypeDesc
            select new { employeeType.EmployeeId, Description = type.EmpTypeDesc.TrimEnd() })
            .ToListAsync(ct);
        return rows.GroupBy(r => r.EmployeeId).ToDictionary(g => g.Key, g => string.Join(", ", g.Select(r => r.Description)));
    }

    private sealed class EmployeeRow
    {
        public Employee Employee { get; init; } = null!;

        public Country? Country { get; init; }
    }

    private sealed class PhoneRow
    {
        public EmployeePhone Phone { get; init; } = null!;

        public EmpPhoneType Type { get; init; } = null!;

        public Carrier? Carrier { get; init; }
    }
}
