using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Setup.Clients.Contracts;
using Acuative.InsideEdge.Domain.Setup.Clients;

namespace Acuative.InsideEdge.Application.Setup.Clients.Services;

public interface IContractApprovalService : IGenericService<ContractApproval, ContractApprovalDto, CreateContractApprovalRequest, UpdateContractApprovalRequest>
{
}
