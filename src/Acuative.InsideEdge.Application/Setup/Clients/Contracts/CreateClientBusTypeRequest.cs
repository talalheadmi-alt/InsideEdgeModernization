using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Clients.Contracts;

public sealed class CreateClientBusTypeRequest
{
    [Required, StringLength(5)]
    public string? BusTypeCd { get; set; }

    [Required, StringLength(50)]
    public string? BusTypeDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }
}
