using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Clients.Contracts;

public sealed class CreateContractApprovalRequest
{
    [Required, StringLength(3)]
    public string? ContractApprovalCd { get; set; }

    [Required, StringLength(35)]
    public string? ContractApprovalDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }
}
