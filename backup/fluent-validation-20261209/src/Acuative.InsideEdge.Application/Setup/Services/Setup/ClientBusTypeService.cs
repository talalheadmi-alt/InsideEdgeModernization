using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class ClientBusTypeService(IUnitOfWork unitOfWork, IReadRepository<ClientBusType> reader)
    : GenericService<ClientBusType, ClientBusTypeDto, CreateClientBusTypeRequest, UpdateClientBusTypeRequest>(unitOfWork, reader), IClientBusTypeService
{
}
