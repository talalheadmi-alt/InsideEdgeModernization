using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Labor.Contracts;
using Acuative.InsideEdge.Domain.Setup.Labor;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Labor.Services;

public sealed class LaborClassService(
    IUnitOfWork unitOfWork,
    IReadRepository<LaborClass> reader,
    IValidator<CreateLaborClassRequest> createValidator,
    IValidator<UpdateLaborClassRequest> updateValidator)
    : GenericService<LaborClass, LaborClassDto, CreateLaborClassRequest, UpdateLaborClassRequest>(unitOfWork, reader, createValidator, updateValidator), ILaborClassService
{
}
