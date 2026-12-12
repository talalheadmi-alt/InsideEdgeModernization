using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Scheduling.Contracts;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Scheduling.Services;

/// <summary>
/// The Shift Template screen (legacy menu "EmpShiftTemplate", Maintain > Field Technicians): pick a technician, keep its
/// Shift Parameter and its template rows (one per recurrence between two dates).
/// </summary>
public interface IShiftTemplateService
{
    /// <summary>The legacy technician list (paged and sortable), optionally one technician by id.</summary>
    Task<Result<PagedResult<ShiftTechnicianDto>>> GetTechniciansAsync(
        int? employeeId, string? sortBy, bool descending, int page, int pageSize, CancellationToken ct = default);

    /// <summary>Technicians whose last name starts with the text (the shared employee search, limited to the technician list).</summary>
    Task<IReadOnlyList<EmployeeSearchResult>> SearchTechniciansAsync(string? lastName, CancellationToken ct = default);

    /// <summary>The technician with its ARS Valid Ind, Shift Parameter and template rows.</summary>
    Task<Result<ShiftTemplateDetailsDto>> GetAsync(int employeeId, CancellationToken ct = default);

    Task<IReadOnlyList<ShiftRecurrenceOption>> GetRecurrencesAsync(CancellationToken ct = default);

    /// <summary>The legacy Shift Parameter Add: a technician has one parameter.</summary>
    Task<Result<ShiftParameterDto>> CreateParameterAsync(int employeeId, SaveShiftParameterRequest request, CancellationToken ct = default);

    Task<Result<ShiftParameterDto>> UpdateParameterAsync(int employeeId, SaveShiftParameterRequest request, CancellationToken ct = default);

    /// <summary>The legacy Add button: one new template row.</summary>
    Task<Result<ShiftTemplateRowDto>> CreateTemplateAsync(int employeeId, SaveShiftTemplateRowRequest request, CancellationToken ct = default);

    /// <summary>A change to one template row, within what the legacy grid lets change today.</summary>
    Task<Result<ShiftTemplateRowDto>> UpdateTemplateAsync(int employeeId, int templateId, SaveShiftTemplateRowRequest request, CancellationToken ct = default);

    /// <summary>The legacy Add Template button: a new template (one row per recurrence); the current one ends the day before.</summary>
    Task<Result<ShiftTemplateDetailsDto>> AddTemplateAsync(int employeeId, AddShiftTemplateRequest request, CancellationToken ct = default);
}
