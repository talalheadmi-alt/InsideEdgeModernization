using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Products.Contracts;

public sealed class UpdateProdClassRequest
{
    [Required]
    public short? ProdSkillLevel { get; set; }

    [Required, StringLength(35)]
    public string? ProdClassDesc { get; set; }

    [StringLength(50)]
    public string? CiTypeDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}
