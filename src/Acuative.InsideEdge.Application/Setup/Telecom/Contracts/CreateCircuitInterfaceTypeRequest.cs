using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Telecom.Contracts;

public sealed class CreateCircuitInterfaceTypeRequest
{
    [Required, StringLength(8)]
    public string? ConnectorTypeCd { get; set; }

    [Required, StringLength(1)]
    public string? InterfaceTypeCd { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }
}
