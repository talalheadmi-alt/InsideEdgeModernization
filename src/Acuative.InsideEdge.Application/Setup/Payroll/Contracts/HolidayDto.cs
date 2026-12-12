namespace Acuative.InsideEdge.Application.Setup.Payroll.Contracts;

public sealed class HolidayDto
{
    public DateTime HolidayDt { get; set; }
    public string HolidayName { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
