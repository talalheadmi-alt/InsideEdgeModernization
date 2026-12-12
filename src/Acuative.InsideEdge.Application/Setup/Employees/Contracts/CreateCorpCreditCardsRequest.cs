using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Employees.Contracts;

public sealed class CreateCorpCreditCardsRequest
{
    [Required, StringLength(10)]
    public string? CreditCardTypeCd { get; set; }

    [Required, StringLength(35)]
    public string? CreditCardDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }
}
