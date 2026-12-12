namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.order_labor_seg: the labor codes of a labor ticket (key columns only, read-only).</summary>
internal sealed class OrderLaborSegment
{
    public int OlsTicketNumber { get; set; }
    public string LaborCode { get; set; } = null!;
}
