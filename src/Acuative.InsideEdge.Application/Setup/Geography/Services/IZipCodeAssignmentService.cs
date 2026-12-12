using Acuative.InsideEdge.Application.Setup.Geography.Contracts;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Geography.Services;

/// <summary>
/// Maintain > Field Technicians > Zip Code Assignment (legacy menu "Technician Area Assignment"): the zip codes of a
/// technician, and assigning, reassigning and erasing them; the Unassigned Zip popup.
/// </summary>
public interface IZipCodeAssignmentService
{
    Task<Result<IReadOnlyList<WarehouseStateOption>>> GetStatesAsync(string? country, CancellationToken ct = default);

    Task<Result<IReadOnlyList<string>>> GetAreaCodesAsync(string? country, string? state, CancellationToken ct = default);

    Task<Result<IReadOnlyList<string>>> GetCountiesAsync(string? state, CancellationToken ct = default);

    Task<Result<IReadOnlyList<string>>> GetCitiesAsync(string? country, string? state, CancellationToken ct = default);

    /// <summary>Active technicians: digits search the start of the emp_id (legacy), other text the last name.</summary>
    Task<IReadOnlyList<TechnicianOption>> SearchTechniciansAsync(string? search, CancellationToken ct = default);

    Task<Result<TechnicianOption>> FindTechnicianAsync(int employeeId, CancellationToken ct = default);

    Task<Result<PagedResult<AssignedZipCodeDto>>> GetAssignedAsync(
        int employeeId, string? country, string? sort, bool descending, int page, int pageSize, CancellationToken ct = default);

    Task<Result<PagedResult<ZipCodeCandidateDto>>> SearchAsync(SearchZipCodesRequest request, CancellationToken ct = default);

    Task<Result<ZipAssignmentSaveResult>> AssignAsync(int employeeId, AssignZipCodesRequest request, CancellationToken ct = default);

    Task<Result<ZipAssignmentSaveResult>> ReassignAsync(int employeeId, ReassignZipCodesRequest request, CancellationToken ct = default);

    Task<Result<ZipAssignmentSaveResult>> EraseAsync(int employeeId, EraseZipCodesRequest request, CancellationToken ct = default);

    Task<Result<PagedResult<UnassignedZipCodeDto>>> GetUnassignedAsync(
        string? country, string? column, string? @operator, string? value, int page, int pageSize, CancellationToken ct = default);

    Task<Result<ZipAssignmentSaveResult>> AssignUnassignedAsync(AssignUnassignedZipCodesRequest request, CancellationToken ct = default);

    Task<ZipAssignmentOptions> GetOptionsAsync(CancellationToken ct = default);
}
