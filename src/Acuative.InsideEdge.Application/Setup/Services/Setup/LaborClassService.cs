using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class LaborClassService(
    IUnitOfWork unitOfWork,
    IReadRepository<LaborClass> reader,
    IValidator<CreateLaborClassRequest> createValidator,
    IValidator<UpdateLaborClassRequest> updateValidator)
    : GenericService<LaborClass, LaborClassDto, CreateLaborClassRequest, UpdateLaborClassRequest>(unitOfWork, reader, createValidator, updateValidator), ILaborClassService
{
}
