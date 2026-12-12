using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Telecom.Contracts;

public sealed class CreateLineNumOptionRequest
{
    [Required, StringLength(2)]
    public string? LineNumOptionCd { get; set; }

    [Required, StringLength(20)]
    public string? LineNumOptionDesc { get; set; }
}
