using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class ContractApprovalService(
    IUnitOfWork unitOfWork,
    IReadRepository<ContractApproval> reader,
    IValidator<CreateContractApprovalRequest> createValidator,
    IValidator<UpdateContractApprovalRequest> updateValidator)
    : GenericService<ContractApproval, ContractApprovalDto, CreateContractApprovalRequest, UpdateContractApprovalRequest>(unitOfWork, reader, createValidator, updateValidator), IContractApprovalService
{
}
