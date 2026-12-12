using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Products.Contracts;

public sealed class CreateProdTypeRequest
{
    [Required, StringLength(2)]
    public string? ProdTypeCd { get; set; }

    [Required, StringLength(1)]
    public string? ClientOwnedInd { get; set; }

    [Required, StringLength(35)]
    public string? ProdTypeDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    [Required, StringLength(1)]
    public string? EmpOrderInd { get; set; }

    [Required, StringLength(1)]
    public string? VndrOrderInd { get; set; }

    [Required, StringLength(1)]
    public string? ClientOrderInd { get; set; }

    [StringLength(1)]
    public string? MaintResponseInd { get; set; }
}
