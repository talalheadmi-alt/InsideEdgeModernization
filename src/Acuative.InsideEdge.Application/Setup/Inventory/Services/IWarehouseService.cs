using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Domain.Setup.Inventory;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Inventory.Services;

public interface IWarehouseService : IGenericService<Warehouse, WarehouseDto, CreateWarehouseRequest, UpdateWarehouseRequest>
{
    /// <summary>Sub-warehouses (no employee) of a warehouse; not found when the warehouse does not exist.</summary>
    Task<Result<IReadOnlyList<SubWarehouseDto>>> GetSubWarehousesAsync(int whseId, CancellationToken ct = default);

    Task<IReadOnlyList<ParentWarehouseOption>> GetParentWarehousesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<WarehouseEmployeeOption>> GetEmployeesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<WarehouseCountryOption>> GetCountriesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<WarehouseStateOption>> GetStatesAsync(string? country, CancellationToken ct = default);
}
