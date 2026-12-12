using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Administration.Persistence;
using Acuative.InsideEdge.Application.Setup.Clients.Contracts;
using Acuative.InsideEdge.Domain.Setup.Clients;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Clients.Services;

public sealed class ClientBillingTypeService(
    IBusinessDataStore businessData,
    IUnitOfWork unitOfWork,
    IReadRepository<ClientBillingType> reader,
    IValidator<CreateClientBillingTypeRequest> createValidator,
    IValidator<UpdateClientBillingTypeRequest> updateValidator)
    : GenericService<ClientBillingType, ClientBillingTypeDto, CreateClientBillingTypeRequest, UpdateClientBillingTypeRequest>(unitOfWork, reader, createValidator, updateValidator), IClientBillingTypeService
{
    protected override IBusinessDataStore BusinessData => businessData;
}
