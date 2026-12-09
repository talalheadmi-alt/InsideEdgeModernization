using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class ClientBillingFreqService(IUnitOfWork unitOfWork, IReadRepository<ClientBillingFreq> reader)
    : GenericService<ClientBillingFreq, ClientBillingFreqDto, CreateClientBillingFreqRequest, UpdateClientBillingFreqRequest>(unitOfWork, reader), IClientBillingFreqService
{
}
