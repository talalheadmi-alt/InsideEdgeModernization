using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Scheduling.Contracts;

public sealed class CreateSchedActivityTypeRequest
{
    [Required, StringLength(3)]
    public string? ActivityType { get; set; }

    [Required, StringLength(50)]
    public string? ActivityDesc { get; set; }

    [Required, StringLength(1)]
    public string? WorkTimeInd { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    public bool? CommentsReq { get; set; }
}
