using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Labor.Contracts;

public sealed class CreateLaborTypeRequest
{
    [Required, StringLength(3)]
    public string? LaborTypeCd { get; set; }

    [Required, StringLength(30)]
    public string? LaborTypeDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }
}
