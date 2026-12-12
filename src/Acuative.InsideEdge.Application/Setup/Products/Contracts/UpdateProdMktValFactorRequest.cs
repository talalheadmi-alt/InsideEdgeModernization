using System.ComponentModel.DataAnnotations;
using Acuative.InsideEdge.Application.Common.Validation;

namespace Acuative.InsideEdge.Application.Setup.Products.Contracts;

public sealed class UpdateProdMktValFactorRequest
{
    [Required, DecimalPrecision(11, 4)]
    public decimal? Rate { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}
