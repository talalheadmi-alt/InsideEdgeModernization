using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.SharedKernel.Paging;

namespace Acuative.InsideEdge.Application.Setup.Inventory.Persistence;

/// <summary>Read-only queries of the Trucks screen and its Truck Maintenance and History popups.</summary>
public interface ITruckQueries
{
    Task<PagedResult<TruckDto>> GetPageAsync(TruckSearch search, CancellationToken ct = default);

    Task<TruckDto?> FindAsync(int truckId, CancellationToken ct = default);

    /// <summary>True when a truck (active or not) has this assigned truck number (legacy GetTruckDetails).</summary>
    Task<bool> TruckNumberExistsAsync(int truckNumber, CancellationToken ct = default);

    /// <summary>Active employees whose last name, first name or id starts with the text (null: all), by name.</summary>
    Task<IReadOnlyList<TruckEmployeeOption>> SearchEmployeesAsync(string? prefix, int take, CancellationToken ct = default);

    Task<TruckEmployeeOption?> FindEmployeeAsync(int employeeId, CancellationToken ct = default);

    Task<IReadOnlyList<TruckHistoryDto>> GetHistoryAsync(int truckId, CancellationToken ct = default);

    /// <summary>The maintenance records of the truck, newest first (legacy order by maint_dt desc).</summary>
    Task<IReadOnlyList<TruckMaintenanceDto>> GetMaintenanceAsync(int truckId, CancellationToken ct = default);

    Task<TruckMaintenanceDto?> FindMaintenanceAsync(int truckId, DateTime maintenanceDate, CancellationToken ct = default);
}

/// <summary>Writes of the Trucks screen: the legacy procedures usp_Trucks_Save and usp_Trucks_AssignedTo, and the statements of usp_Trucks_SaveTruckMaint.</summary>
public interface ITruckStore
{
    /// <summary>
    /// usp_Trucks_Save: inserts the truck when <paramref name="truckId"/> is 0, otherwise updates it when its
    /// curr_timestamp still matches. Returns the truck id, or null when the procedure saved nothing. Throws
    /// ConcurrencyConflictException when another user changed the truck.
    /// </summary>
    Task<int?> SaveTruckAsync(TruckValues values, int truckId, byte[]? rowVersion, int userId, CancellationToken ct = default);

    /// <summary>
    /// usp_Trucks_AssignedTo: clears employee.truck_id of the truck, sets it on <paramref name="toEmployeeId"/> and,
    /// when the employee changed, writes the truck_chg row and the employees' GPS source.
    /// </summary>
    Task AssignEmployeeAsync(int truckId, int? toEmployeeId, int? fromEmployeeId, int userId, CancellationToken ct = default);

    /// <summary>Inserts a maintenance record (the date plus the server time, 2 ms after a later record of that day); returns its maint_dt.</summary>
    Task<DateTime> InsertMaintenanceAsync(int truckId, TruckMaintenanceValues values, int userId, CancellationToken ct = default);

    /// <summary>
    /// Updates the record when its curr_timestamp still matches; a changed date gets the server time like a new record.
    /// Returns the new maint_dt. Throws ConcurrencyConflictException otherwise.
    /// </summary>
    Task<DateTime> UpdateMaintenanceAsync(int truckId, DateTime originalDate, TruckMaintenanceValues values, byte[] rowVersion, int userId, CancellationToken ct = default);

    /// <summary>Deletes the record when its curr_timestamp still matches; throws ConcurrencyConflictException otherwise.</summary>
    Task DeleteMaintenanceAsync(int truckId, DateTime maintenanceDate, byte[] rowVersion, CancellationToken ct = default);
}
