using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;

namespace Acuative.InsideEdge.Application.Setup.Services;

/// <summary>Client shipping markups. The key is [clientId, contractCd ("" for none), shipCd]; there is no delete.</summary>
public interface ICcShipMethodService : IGenericService<CcShipMethod, CcShipMethodDto, CreateCcShipMethodRequest, UpdateCcShipMethodRequest>
{
    Task<IReadOnlyList<ShipMarkupClientOption>> GetClientsAsync(CancellationToken ct = default);

    Task<IReadOnlyList<ShipMarkupContractOption>> GetContractsAsync(int? clientId, CancellationToken ct = default);

    Task<IReadOnlyList<ShipMarkupMethodOption>> GetShipMethodsAsync(CancellationToken ct = default);
}
