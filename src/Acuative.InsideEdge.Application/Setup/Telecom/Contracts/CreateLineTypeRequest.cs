using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Telecom.Contracts;

public sealed class CreateLineTypeRequest
{
    [Required, StringLength(10)]
    public string? LineTypeCd { get; set; }

    [Required, StringLength(30)]
    public string? LineTypeDesc { get; set; }
}
