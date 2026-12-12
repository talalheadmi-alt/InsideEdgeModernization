using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Shipping.Contracts;
using Acuative.InsideEdge.Domain.Setup.Shipping;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Shipping.Services;

public sealed class ShipToLocationService(
    IUnitOfWork unitOfWork,
    IReadRepository<ShipToLocation> reader,
    IValidator<CreateShipToLocationRequest> createValidator,
    IValidator<UpdateShipToLocationRequest> updateValidator)
    : GenericService<ShipToLocation, ShipToLocationDto, CreateShipToLocationRequest, UpdateShipToLocationRequest>(unitOfWork, reader, createValidator, updateValidator), IShipToLocationService
{
}
