using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.SharedKernel.Paging;

namespace Acuative.InsideEdge.Application.Setup.Employees.Persistence;

/// <summary>Read-only queries of the Employees screen (legacy EmployeeProfile and EmployeeComponent).</summary>
public interface IEmployeeQueries
{
    /// <summary>The legacy Employee_Search, paged and sorted on the server.</summary>
    Task<PagedResult<EmployeeListItemDto>> SearchAsync(
        EmployeeListFilter filter, string? sortBy, bool descending, int page, int pageSize, CancellationToken ct = default);

    /// <summary>Null when the employee does not exist.</summary>
    Task<EmployeeDto?> FindAsync(int employeeId, CancellationToken ct = default);

    Task<bool> ExistsAsync(int employeeId, CancellationToken ct = default);

    /// <summary>Employee_CheckSameNameExists: an employee with exactly this last and first name.</summary>
    Task<bool> NameExistsAsync(string lastName, string firstName, CancellationToken ct = default);

    /// <summary>Employee_GetConflictingEmpIdByLanId: another active employee with the LAN ID, or null.</summary>
    Task<EmployeeReportsToOption?> FindLanIdConflictAsync(int employeeId, string lanId, CancellationToken ct = default);

    /// <summary>Employee_GetHistory (emp_chg).</summary>
    Task<IReadOnlyList<EmployeeHistoryDto>> GetHistoryAsync(int employeeId, CancellationToken ct = default);

    Task<IReadOnlyList<EmployeeTypeLookup>> GetEmployeeTypesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<EmploymentTypeLookup>> GetEmploymentTypesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<EmployeeCodeOption>> GetTitlesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<EmployeeCodeOption>> GetDepartmentsAsync(CancellationToken ct = default);

    Task<IReadOnlyList<EmployeeCodeOption>> GetOfficesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<EmployeeCodeOption>> GetGpsSourcesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<EmployeeReasonOption>> GetReasonCodesAsync(CancellationToken ct = default);

    /// <summary>
    /// Active employees with an employee type (the legacy Reports To list), by id or by the start of the last name and
    /// first name; at most <paramref name="take"/> rows.
    /// </summary>
    Task<IReadOnlyList<EmployeeReportsToOption>> SearchReportsToAsync(
        int? employeeId, string? lastNamePrefix, string? firstNamePrefix, int take, CancellationToken ct = default);

    /// <summary>STR_EMPSKILL_SQL: the skills of the employee.</summary>
    Task<IReadOnlyList<EmployeeSkillDto>> GetSkillsAsync(int employeeId, CancellationToken ct = default);

    /// <summary>STR_EMPCARDS_SQL: the credit cards of the employee.</summary>
    Task<IReadOnlyList<EmployeeCreditCardDto>> GetCreditCardsAsync(int employeeId, CancellationToken ct = default);

    /// <summary>Active corporate credit card types.</summary>
    Task<IReadOnlyList<EmployeeCodeOption>> GetCreditCardTypesAsync(CancellationToken ct = default);
}

/// <summary>Writes of the Employees screen over the legacy tables (shared with the WinForms application).</summary>
public interface IEmployeeStore
{
    /// <summary>
    /// usp_employee_i_u_employee_profile, like the legacy Save: inserts or updates the employee, its employee type, its
    /// warehouse and (with a reason code) the emp_chg history row. Throws ConcurrencyConflictException when the row
    /// version no longer matches.
    /// </summary>
    Task<EmployeeSaveOutcome> SaveAsync(EmployeeSaveValues values, int userId, CancellationToken ct = default);

    /// <summary>The insert of usp_employee_i_u_emp_credit.</summary>
    Task InsertCreditCardAsync(int employeeId, EmployeeCreditCardValues values, int userId, CancellationToken ct = default);

    /// <summary>The update of usp_employee_i_u_emp_credit (the expiration date); throws ConcurrencyConflictException when curr_timestamp changed.</summary>
    Task UpdateCreditCardAsync(int employeeId, EmployeeCreditCardValues values, byte[] rowVersion, int userId, CancellationToken ct = default);

    /// <summary>Deletes the card of the type whose curr_timestamp matches; throws ConcurrencyConflictException otherwise.</summary>
    Task DeleteCreditCardAsync(int employeeId, string typeCode, byte[] rowVersion, CancellationToken ct = default);
}
