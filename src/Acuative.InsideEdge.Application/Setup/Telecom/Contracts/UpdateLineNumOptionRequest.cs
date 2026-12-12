using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Telecom.Contracts;

public sealed class UpdateLineNumOptionRequest
{
    [Required, StringLength(20)]
    public string? LineNumOptionDesc { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}
