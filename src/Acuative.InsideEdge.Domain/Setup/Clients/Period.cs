namespace Acuative.InsideEdge.Domain.Setup.Clients;

public sealed class Period : SetupEntity
{
    public decimal PeriodMo { get; set; }
    public decimal PeriodYr { get; set; }
    public DateTime? StartDt { get; set; }
    public DateTime? EndDt { get; set; }
    public string ClosedInd { get; set; } = "N";
}
