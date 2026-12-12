using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Products.Contracts;

public sealed class UpdateUnitCostAdjRequest
{
    [Required, StringLength(35)]
    public string? UnitCostAdjDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}
