using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Inventory.Contracts;

public sealed class UpdateWhseBinRequest
{
    [StringLength(255)]
    public string? Comments { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}
