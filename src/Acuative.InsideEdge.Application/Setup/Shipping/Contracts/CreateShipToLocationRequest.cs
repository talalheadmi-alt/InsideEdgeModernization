using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Shipping.Contracts;

public sealed class CreateShipToLocationRequest
{
    [Required, StringLength(1)]
    public string? ShipToLocationCd { get; set; }

    [Required, StringLength(20)]
    public string? ShipToLocationDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }
}
