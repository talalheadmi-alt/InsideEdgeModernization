using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Payroll.Contracts;

public sealed class UpdateHolidayRequest
{
    [Required, StringLength(30)]
    public string? HolidayName { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}
