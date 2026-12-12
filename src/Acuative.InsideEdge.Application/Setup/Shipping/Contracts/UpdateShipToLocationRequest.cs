using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Shipping.Contracts;

public sealed class UpdateShipToLocationRequest
{
    [Required, StringLength(20)]
    public string? ShipToLocationDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}
