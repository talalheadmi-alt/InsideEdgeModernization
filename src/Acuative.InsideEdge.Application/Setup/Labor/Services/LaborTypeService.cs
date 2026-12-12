using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Labor.Contracts;
using Acuative.InsideEdge.Domain.Setup.Labor;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Labor.Services;

public sealed class LaborTypeService(
    IUnitOfWork unitOfWork,
    IReadRepository<LaborType> reader,
    IValidator<CreateLaborTypeRequest> createValidator,
    IValidator<UpdateLaborTypeRequest> updateValidator)
    : GenericService<LaborType, LaborTypeDto, CreateLaborTypeRequest, UpdateLaborTypeRequest>(unitOfWork, reader, createValidator, updateValidator), ILaborTypeService
{
}
