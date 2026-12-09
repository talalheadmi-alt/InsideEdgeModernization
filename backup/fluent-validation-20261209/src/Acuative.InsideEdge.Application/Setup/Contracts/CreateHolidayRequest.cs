using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Contracts;

public sealed class CreateHolidayRequest
{
    [Required]
    public DateTime? HolidayDt { get; set; }

    [Required, StringLength(30)]
    public string? HolidayName { get; set; }
}
