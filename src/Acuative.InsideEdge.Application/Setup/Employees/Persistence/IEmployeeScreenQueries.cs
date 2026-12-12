using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.SharedKernel.Paging;

namespace Acuative.InsideEdge.Application.Setup.Employees.Persistence;

/// <summary>Employee search and its combos, shared by the employee phone, skill assignment and login activity screens.</summary>
public interface IEmployeeSearchQueries
{
    /// <summary>Employees whose last name starts with the text (at most 200 rows), like the legacy last name search.</summary>
    Task<IReadOnlyList<EmployeeSearchResult>> SearchByLastNameAsync(string lastNamePrefix, CancellationToken ct = default);

    Task<IReadOnlyList<EmployeeTypeOption>> GetEmployeeTypesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<RegionOption>> GetRegionsAsync(CancellationToken ct = default);

    Task<IReadOnlyList<DispatchZoneOption>> GetDispatchZonesAsync(CancellationToken ct = default);
}

/// <summary>Read-only queries of the Employee Phone Numbers screen (legacy EmpPhone).</summary>
public interface IEmployeePhoneQueries
{
    Task<PagedResult<EmployeePhoneEmployeeDto>> GetEmployeesAsync(EmployeePhoneEmployeeFilter filter, int page, int pageSize, CancellationToken ct = default);

    /// <summary>Null when the employee does not exist.</summary>
    Task<EmployeePhoneEmployeeDto?> FindEmployeeAsync(int employeeId, CancellationToken ct = default);

    Task<IReadOnlyList<EmployeePhoneDto>> GetPhonesAsync(int employeeId, CancellationToken ct = default);

    Task<EmployeePhoneDto?> FindPhoneAsync(int phoneId, CancellationToken ct = default);

    Task<IReadOnlyList<EmployeePhoneTypeOption>> GetPhoneTypesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<PhoneCarrierOption>> GetCarriersAsync(CancellationToken ct = default);

    /// <summary>True when the employee has another phone number (not <paramref name="excludePhoneId"/>) of the type.</summary>
    Task<bool> HasPhoneOfTypeAsync(int employeeId, string typeCode, int? excludePhoneId, CancellationToken ct = default);
}

/// <summary>Stages the changes of the employee phone numbers (dbo.emp_phone_num); the unit of work saves them.</summary>
public interface IEmployeePhoneRepository
{
    Task<StagedEmployeePhone> StageAddAsync(int employeeId, EmployeePhoneValues values, CancellationToken ct = default);

    /// <summary>False when the phone does not belong to the employee. The update matches the row version read.</summary>
    Task<bool> StageUpdateAsync(int employeeId, int phoneId, EmployeePhoneValues values, byte[] rowVersion, CancellationToken ct = default);

    /// <summary>False when the phone does not belong to the employee.</summary>
    Task<bool> StageDeleteAsync(int employeeId, int phoneId, CancellationToken ct = default);
}

/// <summary>Read-only queries of the Employee Skill Assignment screen (legacy EmployeeSkillAssignment).</summary>
public interface IEmployeeSkillQueries
{
    Task<PagedResult<EmployeeSkillAssignmentDto>> GetAssignmentsAsync(EmployeeSkillFilter filter, int page, int pageSize, CancellationToken ct = default);

    /// <summary>Active employees of the filter without the skill (<see cref="EmployeeSkillFilter.SkillCode"/> is required).</summary>
    Task<IReadOnlyList<SkillCandidateDto>> GetCandidatesAsync(EmployeeSkillFilter filter, CancellationToken ct = default);

    Task<IReadOnlyList<EmployeeSkillOption>> GetSkillsAsync(CancellationToken ct = default);

    /// <summary>The ids among <paramref name="employeeIds"/> that are active employees.</summary>
    Task<IReadOnlyList<int>> GetActiveEmployeeIdsAsync(IReadOnlyCollection<int> employeeIds, CancellationToken ct = default);

    /// <summary>The employee name and its first employee type (the legacy GetEmpNameType), null when unknown.</summary>
    Task<EmployeeSearchResult?> FindEmployeeAsync(int employeeId, CancellationToken ct = default);
}

/// <summary>Read-only queries of the Employee Login Activity screen (legacy EmpLoginActivity).</summary>
public interface ILoginActivityQueries
{
    Task<PagedResult<LoginActivityRowDto>> SearchAsync(LoginActivityFilter filter, int page, int pageSize, CancellationToken ct = default);

    /// <summary>The employee of the Reset Password mode, null when the id is unknown.</summary>
    Task<LoginActivityEmployeeDto?> FindEmployeeAsync(int employeeId, CancellationToken ct = default);
}

/// <summary>Writes of the Employee Login Activity screen. They call the legacy procedures, so the rows look like the WinForms ones.</summary>
public interface ILoginActivityStore
{
    /// <summary>
    /// usp_employee_u_emp_login_activity: marks today's password change of the employee as reset by an administrator
    /// (so the employee may change it again today). True when a row was marked.
    /// </summary>
    Task<bool> MarkTodaysPasswordChangeAsResetAsync(int employeeId, int administratorId, CancellationToken ct = default);

    /// <summary>usp_employee_i_emp_login_activity: the "Reset password by system admin." row (forgot_pw Y, reset_pw_by_admin Y).</summary>
    Task AddAdministratorResetAsync(int employeeId, string? ipAddress, int administratorId, string comments, CancellationToken ct = default);
}
