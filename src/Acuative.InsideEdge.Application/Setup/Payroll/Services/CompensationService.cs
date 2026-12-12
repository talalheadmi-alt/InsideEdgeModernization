using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Payroll.Contracts;
using Acuative.InsideEdge.Domain.Setup.Payroll;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Payroll.Services;

public sealed class CompensationService(
    IUnitOfWork unitOfWork,
    IReadRepository<Compensation> reader,
    IValidator<CreateCompensationRequest> createValidator,
    IValidator<UpdateCompensationRequest> updateValidator)
    : GenericService<Compensation, CompensationDto, CreateCompensationRequest, UpdateCompensationRequest>(unitOfWork, reader, createValidator, updateValidator), ICompensationService
{
}
