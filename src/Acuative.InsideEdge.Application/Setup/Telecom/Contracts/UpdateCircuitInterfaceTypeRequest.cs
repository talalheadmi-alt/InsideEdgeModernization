using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Telecom.Contracts;

public sealed class UpdateCircuitInterfaceTypeRequest
{
    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}
