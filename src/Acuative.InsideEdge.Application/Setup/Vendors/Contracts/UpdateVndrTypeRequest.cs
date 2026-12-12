using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Vendors.Contracts;

public sealed class UpdateVndrTypeRequest
{
    [Required, StringLength(20)]
    public string? VndrTypeDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}
