using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using Acuative.InsideEdge.Domain.Setup.Products;

namespace Acuative.InsideEdge.Application.Setup.Products.Services;

public interface IManufacturerService : IGenericService<Manufacturer, ManufacturerDto, CreateManufacturerRequest, UpdateManufacturerRequest>
{
    Task<IReadOnlyList<WarehouseCountryOption>> GetCountriesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<WarehouseStateOption>> GetStatesAsync(string? country, CancellationToken ct = default);
}
