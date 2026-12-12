using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Telecom.Contracts;

public sealed class UpdateLineTypeRequest
{
    [Required, StringLength(30)]
    public string? LineTypeDesc { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}
