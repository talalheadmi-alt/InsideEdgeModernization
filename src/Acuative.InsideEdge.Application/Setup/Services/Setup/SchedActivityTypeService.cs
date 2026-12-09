using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class SchedActivityTypeService(
    IUnitOfWork unitOfWork,
    IReadRepository<SchedActivityType> reader,
    IValidator<CreateSchedActivityTypeRequest> createValidator,
    IValidator<UpdateSchedActivityTypeRequest> updateValidator)
    : GenericService<SchedActivityType, SchedActivityTypeDto, CreateSchedActivityTypeRequest, UpdateSchedActivityTypeRequest>(unitOfWork, reader, createValidator, updateValidator), ISchedActivityTypeService
{
}
