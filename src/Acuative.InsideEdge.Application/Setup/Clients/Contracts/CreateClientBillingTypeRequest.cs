using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Clients.Contracts;

public sealed class CreateClientBillingTypeRequest
{
    [Required, StringLength(3)]
    public string? BillingTypeCd { get; set; }

    [Required, StringLength(80)]
    public string? BillingDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    [Required, StringLength(1)]
    public string? BillingTypeInd { get; set; }
}
