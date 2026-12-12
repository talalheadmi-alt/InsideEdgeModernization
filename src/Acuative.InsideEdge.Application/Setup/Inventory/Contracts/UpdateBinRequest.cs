using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Inventory.Contracts;

public sealed class UpdateBinRequest
{
    [StringLength(255)]
    public string? Comments { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}
