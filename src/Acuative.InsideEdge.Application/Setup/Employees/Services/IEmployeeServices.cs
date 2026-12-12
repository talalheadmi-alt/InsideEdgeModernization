using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Employees.Services;

/// <summary>Employees (legacy menu "Employee", form EmployeeProfile): search, add, change and the history of an employee.</summary>
public interface IEmployeeService
{
    Task<Result<PagedResult<EmployeeListItemDto>>> SearchAsync(EmployeeSearchRequest request, CancellationToken ct = default);

    Task<Result<EmployeeDto>> GetAsync(int employeeId, CancellationToken ct = default);

    /// <summary>Conflict "employee.same_name" when an employee with the name exists and the request does not allow it.</summary>
    Task<Result<EmployeeCreatedDto>> CreateAsync(CreateEmployeeRequest request, CancellationToken ct = default);

    Task<Result<EmployeeDto>> UpdateAsync(int employeeId, UpdateEmployeeRequest request, CancellationToken ct = default);

    Task<Result<IReadOnlyList<EmployeeHistoryDto>>> GetHistoryAsync(int employeeId, CancellationToken ct = default);

    /// <summary>The user's field-level permission of the address fields.</summary>
    Task<EmployeeOptions> GetOptionsAsync(CancellationToken ct = default);

    Task<IReadOnlyList<EmployeeTypeLookup>> GetEmployeeTypesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<EmploymentTypeLookup>> GetEmploymentTypesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<EmployeeCodeOption>> GetTitlesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<EmployeeCodeOption>> GetDepartmentsAsync(CancellationToken ct = default);

    Task<IReadOnlyList<EmployeeCodeOption>> GetOfficesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<RegionOption>> GetRegionsAsync(CancellationToken ct = default);

    Task<IReadOnlyList<DispatchZoneOption>> GetDispatchZonesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<EmployeeCodeOption>> GetGpsSourcesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<EmployeeReasonOption>> GetReasonCodesAsync(CancellationToken ct = default);

    /// <summary>Active employees by id (a number) or by "Last" / "Last, First" (the start of the names); at most 50.</summary>
    Task<IReadOnlyList<EmployeeReportsToOption>> SearchReportsToAsync(string? search, CancellationToken ct = default);

    Task<IReadOnlyList<WarehouseCountryOption>> GetCountriesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<WarehouseStateOption>> GetStatesAsync(string? country, CancellationToken ct = default);
}

/// <summary>The Skill Codes tab of the Employee form (emp_emp_skill_set).</summary>
public interface IEmployeeSkillService
{
    Task<Result<IReadOnlyList<EmployeeSkillDto>>> GetAsync(int employeeId, CancellationToken ct = default);

    Task<Result<EmployeeSkillDto>> AddAsync(int employeeId, SaveEmployeeSkillRequest request, CancellationToken ct = default);

    Task<Result<EmployeeSkillDto>> UpdateAsync(int employeeId, string skillCode, SaveEmployeeSkillRequest request, CancellationToken ct = default);

    Task<Result> RemoveAsync(int employeeId, string skillCode, byte[]? rowVersion, CancellationToken ct = default);

    Task<IReadOnlyList<EmployeeSkillOption>> GetSkillsAsync(CancellationToken ct = default);

    IReadOnlyList<SkillProficiencyOption> GetProficiencies();
}

/// <summary>The Credit Cards tab of the Employee form (emp_credit).</summary>
public interface IEmployeeCreditCardService
{
    Task<Result<IReadOnlyList<EmployeeCreditCardDto>>> GetAsync(int employeeId, CancellationToken ct = default);

    Task<Result<EmployeeCreditCardDto>> AddAsync(int employeeId, CreateEmployeeCreditCardRequest request, CancellationToken ct = default);

    Task<Result<EmployeeCreditCardDto>> UpdateAsync(int employeeId, string typeCode, UpdateEmployeeCreditCardRequest request, CancellationToken ct = default);

    Task<Result> RemoveAsync(int employeeId, string typeCode, byte[]? rowVersion, CancellationToken ct = default);

    Task<IReadOnlyList<EmployeeCodeOption>> GetTypesAsync(CancellationToken ct = default);
}
