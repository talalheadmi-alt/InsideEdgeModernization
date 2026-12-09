using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class CircuitInterfaceTypeService(
    IUnitOfWork unitOfWork,
    IReadRepository<CircuitInterfaceType> reader,
    IValidator<CreateCircuitInterfaceTypeRequest> createValidator,
    IValidator<UpdateCircuitInterfaceTypeRequest> updateValidator)
    : GenericService<CircuitInterfaceType, CircuitInterfaceTypeDto, CreateCircuitInterfaceTypeRequest, UpdateCircuitInterfaceTypeRequest>(unitOfWork, reader, createValidator, updateValidator), ICircuitInterfaceTypeService
{
}
