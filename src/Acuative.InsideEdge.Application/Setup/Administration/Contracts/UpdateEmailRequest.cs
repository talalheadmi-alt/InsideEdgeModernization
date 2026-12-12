using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Administration.Contracts;

public sealed class UpdateEmailRequest
{
    [Required, StringLength(50)]
    public string? EmailResourceName { get; set; }

    [Required, StringLength(500)]
    public string? EmailFrom { get; set; }

    [Required, StringLength(500)]
    public string? EmailTo { get; set; }

    [StringLength(500)]
    public string? EmailCc { get; set; }

    [StringLength(100)]
    public string? EmailSubject { get; set; }

    [Required]
    public string? EmailBody { get; set; }

    [StringLength(1000)]
    public string? Comments { get; set; }

    [StringLength(500)]
    public string? EmailBcc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    [StringLength(64)]
    public string? MimeType { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}
