using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Administration.Contracts;

public sealed class CreateAppVersionRequest
{
    [Required, StringLength(8)]
    public string? VersionNum { get; set; }

    [Required]
    public DateTime? VersionDt { get; set; }

    [StringLength(500)]
    public string? Comments { get; set; }
}
