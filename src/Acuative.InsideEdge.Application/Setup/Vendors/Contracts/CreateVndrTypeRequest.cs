using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Vendors.Contracts;

public sealed class CreateVndrTypeRequest
{
    [Required, StringLength(2)]
    public string? VndrTypeCd { get; set; }

    [Required, StringLength(20)]
    public string? VndrTypeDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }
}
