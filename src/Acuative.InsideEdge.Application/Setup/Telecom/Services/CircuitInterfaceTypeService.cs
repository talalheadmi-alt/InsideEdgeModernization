using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Telecom.Contracts;
using Acuative.InsideEdge.Domain.Setup.Telecom;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Telecom.Services;

public sealed class CircuitInterfaceTypeService(
    IUnitOfWork unitOfWork,
    IReadRepository<CircuitInterfaceType> reader,
    IValidator<CreateCircuitInterfaceTypeRequest> createValidator,
    IValidator<UpdateCircuitInterfaceTypeRequest> updateValidator)
    : GenericService<CircuitInterfaceType, CircuitInterfaceTypeDto, CreateCircuitInterfaceTypeRequest, UpdateCircuitInterfaceTypeRequest>(unitOfWork, reader, createValidator, updateValidator), ICircuitInterfaceTypeService
{
}
