using System.ComponentModel.DataAnnotations;
using Acuative.InsideEdge.Application.Common.Validation;

namespace Acuative.InsideEdge.Application.Setup.Shipping.Contracts;

public sealed class CreatePackageRequest
{
    [Required, StringLength(18)]
    public string? PackageCd { get; set; }

    [StringLength(35)]
    public string? PackageDesc { get; set; }

    [Required, DecimalPrecision(13, 2)]
    public decimal? MfgListPrice { get; set; }

    [Required, DecimalPrecision(13, 2)]
    public decimal? SalePrice { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    [StringLength(255)]
    public string? Comments { get; set; }
}
