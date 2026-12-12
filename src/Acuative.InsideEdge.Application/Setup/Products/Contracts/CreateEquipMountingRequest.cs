using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Products.Contracts;

public sealed class CreateEquipMountingRequest
{
    [Required, StringLength(10)]
    public string? EquipMountingCd { get; set; }

    [Required, StringLength(35)]
    public string? EquipMountingDesc { get; set; }
}
