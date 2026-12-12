using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Clients.Contracts;

public sealed class UpdateClientBillingFreqRequest
{
    [Required, StringLength(50)]
    public string? BillingFreqDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    [Required, StringLength(1)]
    public string? BillingTypeInd { get; set; }

    public short? BillingMo { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}
