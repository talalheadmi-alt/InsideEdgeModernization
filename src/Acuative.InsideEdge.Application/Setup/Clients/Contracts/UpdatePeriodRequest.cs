using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Clients.Contracts;

public sealed class UpdatePeriodRequest
{
    public DateTime? StartDt { get; set; }

    public DateTime? EndDt { get; set; }

    [StringLength(1)]
    public string? ClosedInd { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}
