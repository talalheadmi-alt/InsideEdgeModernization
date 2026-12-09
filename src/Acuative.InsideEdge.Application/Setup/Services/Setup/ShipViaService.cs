using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class ShipViaService(
    IUnitOfWork unitOfWork,
    IReadRepository<ShipVia> reader,
    IValidator<CreateShipViaRequest> createValidator,
    IValidator<UpdateShipViaRequest> updateValidator)
    : GenericService<ShipVia, ShipViaDto, CreateShipViaRequest, UpdateShipViaRequest>(unitOfWork, reader, createValidator, updateValidator), IShipViaService
{
}
