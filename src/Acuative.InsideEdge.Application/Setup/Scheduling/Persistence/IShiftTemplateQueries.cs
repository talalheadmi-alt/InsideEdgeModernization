using Acuative.InsideEdge.Application.Setup.Scheduling.Contracts;
using Acuative.InsideEdge.SharedKernel.Paging;

namespace Acuative.InsideEdge.Application.Setup.Scheduling.Persistence;

/// <summary>Read-only queries of the Shift Template screen (legacy EmpShiftTemplate).</summary>
public interface IShiftTemplateQueries
{
    /// <summary>
    /// The legacy technician list (ShiftTemplate_GetTech), paged, optionally one technician by id. A known sort key
    /// orders it; otherwise it is by last and first name.
    /// </summary>
    Task<PagedResult<ShiftTechnicianDto>> GetTechniciansAsync(
        int? employeeId, ShiftTechnicianSort? sort, int page, int pageSize, CancellationToken ct = default);

    /// <summary>The technician when the employee is in the legacy technician list; null otherwise.</summary>
    Task<ShiftTechnicianDto?> FindTechnicianAsync(int employeeId, CancellationToken ct = default);

    /// <summary>The ids among <paramref name="employeeIds"/> that are in the legacy technician list.</summary>
    Task<IReadOnlyList<int>> FilterTechniciansAsync(IReadOnlyCollection<int> employeeIds, CancellationToken ct = default);

    /// <summary>employee.emp_360_valid_ind, null when the employee does not exist.</summary>
    Task<string?> FindArsValidIndicatorAsync(int employeeId, CancellationToken ct = default);

    /// <summary>The technician's Shift Parameter, null when it has none.</summary>
    Task<ShiftParameterDto?> FindParameterAsync(int employeeId, CancellationToken ct = default);

    /// <summary>All template rows of the technician (past ones too), by start date.</summary>
    Task<IReadOnlyList<ShiftTemplateRowDto>> GetTemplatesAsync(int employeeId, CancellationToken ct = default);

    /// <summary>The active recurrences, by code (the order the legacy Add Template creates its rows in).</summary>
    Task<IReadOnlyList<ShiftRecurrenceOption>> GetActiveRecurrencesAsync(CancellationToken ct = default);
}

/// <summary>
/// Writes of the Shift Template screen: the statements of the legacy usp_ShiftTemplate_Save. Updates match the
/// curr_timestamp that was read and throw ConcurrencyConflictException otherwise.
/// </summary>
public interface IShiftTemplateStore
{
    Task InsertParameterAsync(int employeeId, ShiftParameterValues values, int userId, CancellationToken ct = default);

    Task UpdateParameterAsync(int employeeId, ShiftParameterValues values, byte[] rowVersion, int userId, CancellationToken ct = default);

    /// <summary>Sets employee.emp_360_valid_ind when it differs (the legacy procedure's employee update).</summary>
    Task SetArsValidIndicatorAsync(int employeeId, string indicator, int userId, CancellationToken ct = default);

    /// <summary>Inserts a template row; returns its emp_shift_id.</summary>
    Task<int> InsertTemplateAsync(int employeeId, ShiftTemplateValues values, int userId, CancellationToken ct = default);

    Task UpdateTemplateAsync(int employeeId, int templateId, ShiftTemplateValues values, byte[] rowVersion, int userId, CancellationToken ct = default);

    /// <summary>Changes the end date of a template row only (Add Template ends the current template).</summary>
    Task EndTemplateAsync(int employeeId, int templateId, DateTime endDate, byte[] rowVersion, int userId, CancellationToken ct = default);
}
