using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class CarrierService(IUnitOfWork unitOfWork, IReadRepository<Carrier> reader)
    : GenericService<Carrier, CarrierDto, CreateCarrierRequest, UpdateCarrierRequest>(unitOfWork, reader), ICarrierService
{
}
