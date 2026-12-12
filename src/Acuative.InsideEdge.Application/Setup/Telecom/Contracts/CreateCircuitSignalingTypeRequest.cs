using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Telecom.Contracts;

public sealed class CreateCircuitSignalingTypeRequest
{
    [Required, StringLength(1)]
    public string? SignalingTypeCd { get; set; }

    [Required, StringLength(35)]
    public string? SignalingTypeDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }
}
