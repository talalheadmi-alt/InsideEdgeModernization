using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Contracts;

public sealed class UpdateEquipMountingRequest
{
    [Required, StringLength(35)]
    public string? EquipMountingDesc { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}
