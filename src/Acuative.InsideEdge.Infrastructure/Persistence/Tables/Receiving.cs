namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.receiving: a receipt's warehouse and date (read-only).</summary>
internal sealed class Receiving
{
    public int ReceivingNumber { get; set; }
    public int? WarehouseId { get; set; }
    public DateTime ReceivedDate { get; set; }
}
