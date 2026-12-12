using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Shipping.Contracts;

public sealed class CreateShipViaRequest
{
    [Required, StringLength(18)]
    public string? ContractCd { get; set; }

    [Required]
    public int? ClientId { get; set; }

    [Required, StringLength(3)]
    public string? CarrierCd { get; set; }
}
