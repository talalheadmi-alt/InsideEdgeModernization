namespace Acuative.InsideEdge.Application.Setup.Clients.Contracts;

public sealed class PeriodDto
{
    public decimal PeriodMo { get; set; }
    public decimal PeriodYr { get; set; }
    public DateTime? StartDt { get; set; }
    public DateTime? EndDt { get; set; }
    public string ClosedInd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
