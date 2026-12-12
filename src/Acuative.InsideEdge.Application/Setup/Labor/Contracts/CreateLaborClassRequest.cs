using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Labor.Contracts;

public sealed class CreateLaborClassRequest
{
    [Required, StringLength(3)]
    public string? LaborClassCd { get; set; }

    [Required, StringLength(35)]
    public string? LaborClassDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }
}
