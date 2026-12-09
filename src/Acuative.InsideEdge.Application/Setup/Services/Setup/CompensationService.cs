using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class CompensationService(
    IUnitOfWork unitOfWork,
    IReadRepository<Compensation> reader,
    IValidator<CreateCompensationRequest> createValidator,
    IValidator<UpdateCompensationRequest> updateValidator)
    : GenericService<Compensation, CompensationDto, CreateCompensationRequest, UpdateCompensationRequest>(unitOfWork, reader, createValidator, updateValidator), ICompensationService
{
}
