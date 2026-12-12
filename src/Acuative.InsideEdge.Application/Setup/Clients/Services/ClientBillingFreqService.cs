using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Administration.Persistence;
using Acuative.InsideEdge.Application.Setup.Clients.Contracts;
using Acuative.InsideEdge.Domain.Setup.Clients;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Clients.Services;

public sealed class ClientBillingFreqService(
    IBusinessDataStore businessData,
    IUnitOfWork unitOfWork,
    IReadRepository<ClientBillingFreq> reader,
    IValidator<CreateClientBillingFreqRequest> createValidator,
    IValidator<UpdateClientBillingFreqRequest> updateValidator)
    : GenericService<ClientBillingFreq, ClientBillingFreqDto, CreateClientBillingFreqRequest, UpdateClientBillingFreqRequest>(unitOfWork, reader, createValidator, updateValidator), IClientBillingFreqService
{
    protected override IBusinessDataStore BusinessData => businessData;
}
