using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Clients.Contracts;
using Acuative.InsideEdge.Domain.Setup.Clients;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Clients.Services;

public sealed class ClientBusTypeService(
    IUnitOfWork unitOfWork,
    IReadRepository<ClientBusType> reader,
    IValidator<CreateClientBusTypeRequest> createValidator,
    IValidator<UpdateClientBusTypeRequest> updateValidator)
    : GenericService<ClientBusType, ClientBusTypeDto, CreateClientBusTypeRequest, UpdateClientBusTypeRequest>(unitOfWork, reader, createValidator, updateValidator), IClientBusTypeService
{
}
