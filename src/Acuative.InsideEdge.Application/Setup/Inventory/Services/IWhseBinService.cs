using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Domain.Setup.Inventory;

namespace Acuative.InsideEdge.Application.Setup.Inventory.Services;

public interface IWhseBinService : IGenericService<WhseBin, WhseBinDto, CreateWhseBinRequest, UpdateWhseBinRequest>
{
    /// <summary>Warehouses a bin can belong to (active parent warehouses).</summary>
    Task<IReadOnlyList<ParentWarehouseOption>> GetWarehousesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<string>> GetRacksAsync(CancellationToken ct = default);

    Task<IReadOnlyList<byte>> GetUprightsAsync(CancellationToken ct = default);

    Task<IReadOnlyList<string>> GetShelvesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<BinLocationOption>> GetBinLocationsAsync(string? rack, byte? upright, CancellationToken ct = default);
}
