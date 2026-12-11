using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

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
