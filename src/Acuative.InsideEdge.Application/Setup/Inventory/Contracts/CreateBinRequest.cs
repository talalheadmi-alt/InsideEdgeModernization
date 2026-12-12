using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Inventory.Contracts;

public sealed class CreateBinRequest
{
    [Required, StringLength(1)]
    public string? Rack { get; set; }

    [Required]
    public byte? Upright { get; set; }

    [Required, StringLength(1)]
    public string? Shelf { get; set; }

    [StringLength(255)]
    public string? Comments { get; set; }
}
