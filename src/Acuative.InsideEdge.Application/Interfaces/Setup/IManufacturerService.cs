using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;

namespace Acuative.InsideEdge.Application.Setup.Services;

public interface IManufacturerService : IGenericService<Manufacturer, ManufacturerDto, CreateManufacturerRequest, UpdateManufacturerRequest>
{
    Task<IReadOnlyList<WarehouseCountryOption>> GetCountriesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<WarehouseStateOption>> GetStatesAsync(string? country, CancellationToken ct = default);
}
