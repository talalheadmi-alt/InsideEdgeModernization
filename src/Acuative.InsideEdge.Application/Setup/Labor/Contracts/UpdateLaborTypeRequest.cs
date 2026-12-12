using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Labor.Contracts;

public sealed class UpdateLaborTypeRequest
{
    [Required, StringLength(30)]
    public string? LaborTypeDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}
