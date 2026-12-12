using System.ComponentModel.DataAnnotations;
using Acuative.InsideEdge.Application.Common.Validation;

namespace Acuative.InsideEdge.Application.Setup.Shipping.Contracts;

public sealed class UpdateCountryShipMethodRequest
{
    [Required, StringLength(3)]
    public string? Country { get; set; }

    [Required, StringLength(3)]
    public string? ShipCd { get; set; }

    public byte? TransitDays { get; set; }

    [DecimalPrecision(5, 2)]
    public decimal? DiscountPct { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}
