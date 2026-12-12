using System.ComponentModel.DataAnnotations;
using Acuative.InsideEdge.Application.Common.Validation;

namespace Acuative.InsideEdge.Application.Setup.Clients.Contracts;

public sealed class CreatePeriodRequest
{
    [Required, DecimalPrecision(2, 0)]
    public decimal? PeriodMo { get; set; }

    [Required, DecimalPrecision(4, 0)]
    public decimal? PeriodYr { get; set; }

    public DateTime? StartDt { get; set; }

    public DateTime? EndDt { get; set; }

    [StringLength(1)]
    public string? ClosedInd { get; set; }
}
