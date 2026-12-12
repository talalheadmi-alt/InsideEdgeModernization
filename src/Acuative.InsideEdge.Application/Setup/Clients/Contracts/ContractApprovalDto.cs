namespace Acuative.InsideEdge.Application.Setup.Clients.Contracts;

public sealed class ContractApprovalDto
{
    public string ContractApprovalCd { get; set; } = string.Empty;
    public string ContractApprovalDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
