using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Labor.Contracts;

public sealed class CreateOrderLaborTypeRequest
{
    [Required, StringLength(3)]
    public string? OrderLaborTypeCd { get; set; }

    [Required, StringLength(35)]
    public string? OrderLaborTypeDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }
}
