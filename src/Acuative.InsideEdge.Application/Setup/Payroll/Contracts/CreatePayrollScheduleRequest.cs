using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Payroll.Contracts;

public sealed class CreatePayrollScheduleRequest
{
    [Required]
    public DateTime? StartDt { get; set; }

    [Required]
    public DateTime? EndDt { get; set; }

    [Required]
    public DateTime? PayDt { get; set; }

    [Required]
    public byte? PayrollNum { get; set; }

    [Required]
    public short? W2Year { get; set; }

    [StringLength(1)]
    public string? ClosedInd { get; set; }
}
