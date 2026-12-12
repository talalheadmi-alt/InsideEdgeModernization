namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.order_prod_chg: the status change log of a product ticket, its key and reason columns (read-only).</summary>
internal sealed class OrderProductChange
{
    public int OpsTicketNumber { get; set; }
    public DateTime LastChangedDate { get; set; }
    public string? ReasonCodeType { get; set; }
    public string? ReasonCode { get; set; }
}
