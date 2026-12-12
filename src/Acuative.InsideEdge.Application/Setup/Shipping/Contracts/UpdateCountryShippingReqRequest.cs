using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Shipping.Contracts;

public sealed class UpdateCountryShippingReqRequest
{
    [Required, StringLength(3)]
    public string? Country { get; set; }

    [Required, StringLength(1)]
    public string? ReqInd { get; set; }

    [StringLength(8000)]
    public string? Comments { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    public short? LineItemNum { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}
