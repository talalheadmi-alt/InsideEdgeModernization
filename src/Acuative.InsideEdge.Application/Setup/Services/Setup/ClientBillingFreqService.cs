using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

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
