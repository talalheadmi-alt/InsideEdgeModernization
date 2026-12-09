using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class ShipToLocationService(
    IUnitOfWork unitOfWork,
    IReadRepository<ShipToLocation> reader,
    IValidator<CreateShipToLocationRequest> createValidator,
    IValidator<UpdateShipToLocationRequest> updateValidator)
    : GenericService<ShipToLocation, ShipToLocationDto, CreateShipToLocationRequest, UpdateShipToLocationRequest>(unitOfWork, reader, createValidator, updateValidator), IShipToLocationService
{
}
