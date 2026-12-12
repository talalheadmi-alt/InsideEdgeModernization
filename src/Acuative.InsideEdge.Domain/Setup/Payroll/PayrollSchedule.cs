namespace Acuative.InsideEdge.Domain.Setup.Payroll;

public sealed class PayrollSchedule : SetupEntity
{
    public DateTime StartDt { get; set; }
    public DateTime EndDt { get; set; }
    public DateTime PayDt { get; set; }
    public byte PayrollNum { get; set; }
    public short W2Year { get; set; }
    public string? ClosedInd { get; set; }
}
