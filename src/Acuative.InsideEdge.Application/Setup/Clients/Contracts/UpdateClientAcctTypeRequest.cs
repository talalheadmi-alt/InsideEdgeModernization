using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Clients.Contracts;

public sealed class UpdateClientAcctTypeRequest
{
    [Required, StringLength(50)]
    public string? AcctTypeDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    [StringLength(4)]
    public string? GlAcctTypeCd { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}
