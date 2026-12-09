using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class ShipCarrierService(IUnitOfWork unitOfWork, IReadRepository<ShipCarrier> reader)
    : GenericService<ShipCarrier, ShipCarrierDto, CreateShipCarrierRequest, UpdateShipCarrierRequest>(unitOfWork, reader), IShipCarrierService
{
}
