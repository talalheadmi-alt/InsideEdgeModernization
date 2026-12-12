using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Inventory.Services;

/// <summary>The Trucks screen (legacy menu "Trucks"): trucks, their assigned employee, the history and the dropdowns.</summary>
public interface ITruckService
{
    Task<Result<PagedResult<TruckDto>>> GetPageAsync(TruckListQuery query, CancellationToken ct = default);

    Task<Result<TruckDto>> GetAsync(int truckId, CancellationToken ct = default);

    Task<Result<TruckDto>> CreateAsync(CreateTruckRequest request, CancellationToken ct = default);

    Task<Result<TruckDto>> UpdateAsync(int truckId, UpdateTruckRequest request, CancellationToken ct = default);

    /// <summary>The legacy History popup: the assignment changes of the truck (truck_chg).</summary>
    Task<Result<IReadOnlyList<TruckHistoryDto>>> GetHistoryAsync(int truckId, CancellationToken ct = default);

    /// <summary>Active employees whose last name, first name or id starts with the text (at most 50 rows).</summary>
    Task<IReadOnlyList<TruckEmployeeOption>> SearchEmployeesAsync(string? search, CancellationToken ct = default);

    /// <summary>One employee, active or not (to show a stored employee).</summary>
    Task<Result<TruckEmployeeOption>> GetEmployeeAsync(int employeeId, CancellationToken ct = default);

    /// <summary>The signed-in user's sub-form permission "TruckMaintain".</summary>
    Task<TruckOptions> GetOptionsAsync(CancellationToken ct = default);
}

/// <summary>The Truck Maintenance popup (truck_maint): the maintenance records of a truck.</summary>
public interface ITruckMaintenanceService
{
    Task<Result<IReadOnlyList<TruckMaintenanceDto>>> GetAsync(int truckId, CancellationToken ct = default);

    Task<Result<TruckMaintenanceDto>> CreateAsync(int truckId, SaveTruckMaintenanceRequest request, CancellationToken ct = default);

    Task<Result<TruckMaintenanceDto>> UpdateAsync(int truckId, DateTime maintenanceDate, SaveTruckMaintenanceRequest request, CancellationToken ct = default);

    Task<Result> DeleteAsync(int truckId, DateTime maintenanceDate, byte[]? rowVersion, CancellationToken ct = default);
}
