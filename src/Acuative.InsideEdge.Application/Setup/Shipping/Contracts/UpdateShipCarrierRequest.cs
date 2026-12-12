using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Shipping.Contracts;

public sealed class UpdateShipCarrierRequest
{
    [StringLength(25)]
    public string? CarrierDesc { get; set; }

    [StringLength(50)]
    public string? CarrierWebAddr { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}
