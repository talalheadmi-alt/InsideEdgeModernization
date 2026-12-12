using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Employees.Contracts;

public sealed class UpdateCorpCreditCardsRequest
{
    [Required, StringLength(35)]
    public string? CreditCardDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}
