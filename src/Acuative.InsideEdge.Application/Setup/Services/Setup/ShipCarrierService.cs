using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class ShipCarrierService(
    IUnitOfWork unitOfWork,
    IReadRepository<ShipCarrier> reader,
    IValidator<CreateShipCarrierRequest> createValidator,
    IValidator<UpdateShipCarrierRequest> updateValidator)
    : GenericService<ShipCarrier, ShipCarrierDto, CreateShipCarrierRequest, UpdateShipCarrierRequest>(unitOfWork, reader, createValidator, updateValidator), IShipCarrierService
{
}
