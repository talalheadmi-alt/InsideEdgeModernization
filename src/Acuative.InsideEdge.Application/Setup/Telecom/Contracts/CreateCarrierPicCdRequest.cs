using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Telecom.Contracts;

public sealed class CreateCarrierPicCdRequest
{
    [Required]
    public int? CarrierId { get; set; }

    [Required, StringLength(7)]
    public string? PicCd { get; set; }

    [StringLength(25)]
    public string? PicCdDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }
}
