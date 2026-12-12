using System.ComponentModel.DataAnnotations;
using Acuative.InsideEdge.Application.Common.Validation;

namespace Acuative.InsideEdge.Application.Setup.Shipping.Contracts;

public sealed class CreateShipMethodRequest
{
    [Required, StringLength(3)]
    public string? ShipCd { get; set; }

    [Required, StringLength(35)]
    public string? ShipDesc { get; set; }

    [DecimalPrecision(5, 2)]
    public decimal? DiscountPct { get; set; }

    [Required]
    public byte? BusinessDays { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    [StringLength(3)]
    public string? CarrierCd { get; set; }

    [DecimalPrecision(5, 2)]
    public decimal? MarkupPct { get; set; }
}
