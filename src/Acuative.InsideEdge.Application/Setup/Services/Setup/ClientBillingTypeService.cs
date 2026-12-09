using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class ClientBillingTypeService(
    IUnitOfWork unitOfWork,
    IReadRepository<ClientBillingType> reader,
    IValidator<CreateClientBillingTypeRequest> createValidator,
    IValidator<UpdateClientBillingTypeRequest> updateValidator)
    : GenericService<ClientBillingType, ClientBillingTypeDto, CreateClientBillingTypeRequest, UpdateClientBillingTypeRequest>(unitOfWork, reader, createValidator, updateValidator), IClientBillingTypeService
{
}
