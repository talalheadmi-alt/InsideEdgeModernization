using System.ComponentModel.DataAnnotations;
using Acuative.InsideEdge.Application.Common.Validation;

namespace Acuative.InsideEdge.Application.Setup.Payroll.Contracts;

public sealed class CreateCompensationRequest
{
    [Required, StringLength(2)]
    public string? CompCd { get; set; }

    [StringLength(50)]
    public string? CompDesc { get; set; }

    [DecimalPrecision(9, 2)]
    public decimal? CompAmt { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }
}
