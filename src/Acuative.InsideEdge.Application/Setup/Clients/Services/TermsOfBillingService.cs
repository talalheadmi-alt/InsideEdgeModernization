using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Clients.Contracts;
using Acuative.InsideEdge.Domain.Setup.Clients;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Clients.Services;

public sealed class TermsOfBillingService(
    IUnitOfWork unitOfWork,
    IReadRepository<TermsOfBilling> reader,
    IValidator<CreateTermsOfBillingRequest> createValidator,
    IValidator<UpdateTermsOfBillingRequest> updateValidator)
    : GenericService<TermsOfBilling, TermsOfBillingDto, CreateTermsOfBillingRequest, UpdateTermsOfBillingRequest>(unitOfWork, reader, createValidator, updateValidator), ITermsOfBillingService
{
}
