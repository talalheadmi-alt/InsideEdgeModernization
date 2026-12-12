using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Administration.Persistence;
using Acuative.InsideEdge.Application.Setup.Clients.Contracts;
using Acuative.InsideEdge.Domain.Setup.Clients;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Clients.Services;

public sealed class ContractCoverageService(
    IBusinessDataStore businessData,
    IUnitOfWork unitOfWork,
    IReadRepository<ContractCoverage> reader,
    IValidator<CreateContractCoverageRequest> createValidator,
    IValidator<UpdateContractCoverageRequest> updateValidator)
    : GenericService<ContractCoverage, ContractCoverageDto, CreateContractCoverageRequest, UpdateContractCoverageRequest>(unitOfWork, reader, createValidator, updateValidator), IContractCoverageService
{
    protected override IBusinessDataStore BusinessData => businessData;
}
