using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Contracts;

public sealed class CreateContactTypeRequest
{
    [Required, StringLength(3)]
    public string? ContactTypeCd { get; set; }

    [Required, StringLength(35)]
    public string? ContactTypeDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }
}
