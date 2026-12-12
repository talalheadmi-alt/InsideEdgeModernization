using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Clients.Contracts;

public sealed class CreateTermsOfBillingRequest
{
    [Required, StringLength(10)]
    public string? TermsCd { get; set; }

    [Required, StringLength(35)]
    public string? TermsCdDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }
}
