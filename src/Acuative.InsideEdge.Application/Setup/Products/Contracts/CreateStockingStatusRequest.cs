using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Products.Contracts;

public sealed class CreateStockingStatusRequest
{
    [Required, StringLength(3)]
    public string? StockingCd { get; set; }

    [Required, StringLength(35)]
    public string? StockingDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }
}
