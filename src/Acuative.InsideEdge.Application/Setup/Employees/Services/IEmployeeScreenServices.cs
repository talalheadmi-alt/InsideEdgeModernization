using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Employees.Services;

/// <summary>Employee Phone Numbers (legacy menu "EmpPhone"): search an employee, then keep its phone numbers.</summary>
public interface IEmployeePhoneService
{
    Task<IReadOnlyList<EmployeeSearchResult>> SearchByLastNameAsync(string? lastName, CancellationToken ct = default);

    Task<Result<PagedResult<EmployeePhoneEmployeeDto>>> GetEmployeesAsync(
        int? employeeId, string? employeeTypeCode, int? region, bool activeOnly, int page, int pageSize, CancellationToken ct = default);

    /// <summary>Not found when the employee does not exist.</summary>
    Task<Result<EmployeePhonesDto>> GetPhonesAsync(int employeeId, CancellationToken ct = default);

    Task<Result<EmployeePhoneDto>> CreateAsync(int employeeId, CreateEmployeePhoneRequest request, CancellationToken ct = default);

    Task<Result<EmployeePhoneDto>> UpdateAsync(int employeeId, int phoneId, UpdateEmployeePhoneRequest request, CancellationToken ct = default);

    Task<Result> DeleteAsync(int employeeId, int phoneId, CancellationToken ct = default);

    Task<IReadOnlyList<EmployeeTypeOption>> GetEmployeeTypesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<RegionOption>> GetRegionsAsync(CancellationToken ct = default);

    Task<IReadOnlyList<EmployeePhoneTypeOption>> GetPhoneTypesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<PhoneCarrierOption>> GetCarriersAsync(CancellationToken ct = default);
}

/// <summary>Employee Skill Assignment (legacy menu "Employee Skill Assignment"): the skills of employees.</summary>
public interface IEmployeeSkillAssignmentService
{
    Task<IReadOnlyList<EmployeeSearchResult>> SearchByLastNameAsync(string? lastName, CancellationToken ct = default);

    Task<PagedResult<EmployeeSkillAssignmentDto>> GetAssignmentsAsync(EmployeeSkillFilter filter, int page, int pageSize, CancellationToken ct = default);

    /// <summary>Validation error without a skill code.</summary>
    Task<Result<IReadOnlyList<SkillCandidateDto>>> GetCandidatesAsync(EmployeeSkillFilter filter, CancellationToken ct = default);

    /// <summary>The legacy employee label of the search: the employee and its first type, not found when unknown.</summary>
    Task<Result<EmployeeSearchResult>> FindEmployeeAsync(int employeeId, CancellationToken ct = default);

    Task<Result<SaveEmployeeSkillsResult>> SaveAsync(SaveEmployeeSkillsRequest request, CancellationToken ct = default);

    Task<IReadOnlyList<EmployeeSkillOption>> GetSkillsAsync(CancellationToken ct = default);

    IReadOnlyList<SkillProficiencyOption> GetProficiencies();

    Task<IReadOnlyList<EmployeeTypeOption>> GetEmployeeTypesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<RegionOption>> GetRegionsAsync(CancellationToken ct = default);

    Task<IReadOnlyList<DispatchZoneOption>> GetDispatchZonesAsync(CancellationToken ct = default);
}

/// <summary>Employee Login Activity (legacy menu "EmpLoginActivity"): search the activity and reset a password.</summary>
public interface IEmployeeLoginActivityService
{
    Task<IReadOnlyList<EmployeeSearchResult>> SearchByLastNameAsync(string? lastName, CancellationToken ct = default);

    IReadOnlyList<LoginActivityTypeOption> GetActivityTypes();

    Task<Result<PagedResult<LoginActivityRowDto>>> SearchAsync(
        int? employeeId, string? activityType, DateTime? startDate, DateTime? endDate, int page, int pageSize, CancellationToken ct = default);

    /// <summary>Validation error for an unknown employee id (legacy message 1111732).</summary>
    Task<Result<LoginActivityEmployeeDto>> GetEmployeeAsync(int employeeId, CancellationToken ct = default);

    /// <summary>Sets a temporary password and mails it to the employee. The password is never returned.</summary>
    Task<Result<ResetPasswordResultDto>> ResetPasswordAsync(int employeeId, CancellationToken ct = default);
}
