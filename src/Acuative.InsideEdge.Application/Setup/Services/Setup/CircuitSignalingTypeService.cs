using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class CircuitSignalingTypeService(
    IUnitOfWork unitOfWork,
    IReadRepository<CircuitSignalingType> reader,
    IValidator<CreateCircuitSignalingTypeRequest> createValidator,
    IValidator<UpdateCircuitSignalingTypeRequest> updateValidator)
    : GenericService<CircuitSignalingType, CircuitSignalingTypeDto, CreateCircuitSignalingTypeRequest, UpdateCircuitSignalingTypeRequest>(unitOfWork, reader, createValidator, updateValidator), ICircuitSignalingTypeService
{
}
