using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Clients;

public sealed class ContractApproval : SetupEntity, IHasActiveFlag
{
    public string ContractApprovalCd { get; set; } = string.Empty;
    public string ContractApprovalDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
}
