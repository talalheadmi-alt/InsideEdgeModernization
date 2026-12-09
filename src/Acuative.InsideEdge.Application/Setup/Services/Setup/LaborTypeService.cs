using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class LaborTypeService(
    IUnitOfWork unitOfWork,
    IReadRepository<LaborType> reader,
    IValidator<CreateLaborTypeRequest> createValidator,
    IValidator<UpdateLaborTypeRequest> updateValidator)
    : GenericService<LaborType, LaborTypeDto, CreateLaborTypeRequest, UpdateLaborTypeRequest>(unitOfWork, reader, createValidator, updateValidator), ILaborTypeService
{
}
