using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;

namespace Acuative.InsideEdge.Application.Setup.Inventory.Persistence;

/// <summary>The warehouse columns the save rules look at.</summary>
public sealed record WarehouseFacts(int WhseId, string ActiveInd, int? EmpId, int? ParentWhseId)
{
    /// <summary>Legacy parent-warehouse combo: active, no employee and no parent.</summary>
    public bool IsActiveParent => ActiveInd == "Y" && EmpId is null && ParentWhseId is null;
}

/// <summary>An employee and its employee type codes (emp_emp_type; an employee can have several).</summary>
public sealed record EmployeeFacts(int EmpId, IReadOnlyList<string> TypeCodes);

/// <summary>Read-only queries of the Warehouse and Warehouse Bin screens: save rules and dropdown sources.</summary>
public interface IWarehouseQueries
{
    Task<bool> IsActiveCountryAsync(string country, CancellationToken ct = default);

    /// <summary>Null when the employee does not exist.</summary>
    Task<EmployeeFacts?> FindEmployeeAsync(int empId, CancellationToken ct = default);

    /// <summary>The first non-depot warehouse of the employee other than <paramref name="excludeWhseId"/>, or null.</summary>
    Task<int?> FindOtherNonDepotWarehouseAsync(int empId, int? excludeWhseId, CancellationToken ct = default);

    /// <summary>Test rooms under the parent other than <paramref name="excludeWhseId"/>.</summary>
    Task<int> CountTestRoomsAsync(int parentWhseId, int? excludeWhseId, CancellationToken ct = default);

    Task<WarehouseFacts?> FindWarehouseAsync(int whseId, CancellationToken ct = default);

    Task<bool> BinExistsAsync(string rack, byte upright, string shelf, CancellationToken ct = default);

    Task<IReadOnlyList<SubWarehouseDto>> GetSubWarehousesAsync(int parentWhseId, CancellationToken ct = default);

    Task<IReadOnlyList<ParentWarehouseOption>> GetParentWarehousesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<WarehouseEmployeeOption>> GetEmployeesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<WarehouseCountryOption>> GetCountriesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<WarehouseStateOption>> GetStatesAsync(string? country, CancellationToken ct = default);

    Task<IReadOnlyList<string>> GetBinRacksAsync(CancellationToken ct = default);

    Task<IReadOnlyList<byte>> GetBinUprightsAsync(CancellationToken ct = default);

    Task<IReadOnlyList<string>> GetBinShelvesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<BinLocationOption>> GetBinLocationsAsync(string? rack, byte? upright, CancellationToken ct = default);
}
