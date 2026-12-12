using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Shipping.Contracts;
using Acuative.InsideEdge.Domain.Setup.Shipping;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Shipping.Services;

public sealed class ShipMethodService(
    IUnitOfWork unitOfWork,
    IReadRepository<ShipMethod> reader,
    IValidator<CreateShipMethodRequest> createValidator,
    IValidator<UpdateShipMethodRequest> updateValidator)
    : GenericService<ShipMethod, ShipMethodDto, CreateShipMethodRequest, UpdateShipMethodRequest>(unitOfWork, reader, createValidator, updateValidator), IShipMethodService
{
}
