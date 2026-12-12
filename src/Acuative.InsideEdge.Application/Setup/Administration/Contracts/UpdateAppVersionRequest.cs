using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Administration.Contracts;

public sealed class UpdateAppVersionRequest
{
    [Required]
    public DateTime? VersionDt { get; set; }

    [StringLength(500)]
    public string? Comments { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}
