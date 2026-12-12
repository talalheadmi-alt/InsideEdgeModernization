using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Shipping.Contracts;

public sealed class UpdateShipViaRequest
{
    [Required]
    public byte[]? RowVersion { get; set; }
}
