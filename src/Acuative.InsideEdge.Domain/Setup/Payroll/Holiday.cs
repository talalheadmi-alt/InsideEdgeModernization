namespace Acuative.InsideEdge.Domain.Setup.Payroll;

public sealed class Holiday : SetupEntity
{
    public DateTime HolidayDt { get; set; }
    public string HolidayName { get; set; } = string.Empty;
}
