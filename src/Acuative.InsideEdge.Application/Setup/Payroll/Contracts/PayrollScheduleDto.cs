namespace Acuative.InsideEdge.Application.Setup.Payroll.Contracts;

public sealed class PayrollScheduleDto
{
    public DateTime StartDt { get; set; }
    public DateTime EndDt { get; set; }
    public DateTime PayDt { get; set; }
    public byte PayrollNum { get; set; }
    public short W2Year { get; set; }
    public string? ClosedInd { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
