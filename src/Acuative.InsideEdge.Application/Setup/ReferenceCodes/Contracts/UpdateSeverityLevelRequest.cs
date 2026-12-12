using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.ReferenceCodes.Contracts;

public sealed class UpdateSeverityLevelRequest
{
    [Required]
    public int? ResponseMinutes { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    [Required, StringLength(35)]
    public string? SeverityLevelDesc { get; set; }

    public int? ResolveMinutes { get; set; }

    [StringLength(1)]
    public string? SendResponseAlert { get; set; }

    [StringLength(1)]
    public string? SendResolveAlert { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}
