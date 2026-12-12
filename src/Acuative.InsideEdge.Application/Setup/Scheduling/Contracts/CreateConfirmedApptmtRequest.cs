using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Scheduling.Contracts;

public sealed class CreateConfirmedApptmtRequest
{
    [Required, StringLength(1)]
    public string? ConfirmedApptmtInd { get; set; }

    [Required, StringLength(35)]
    public string? ConfirmedApptmtDesc { get; set; }

    [StringLength(8)]
    public string? DueTime { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    public int? StartTimeMinutes { get; set; }
}
