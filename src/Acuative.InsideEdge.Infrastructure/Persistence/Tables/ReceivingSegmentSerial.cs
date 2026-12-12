namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.recv_seg_ser: the serial numbers of a receipt line (key columns only, read-only).</summary>
internal sealed class ReceivingSegmentSerial
{
    public int ReceivingNumber { get; set; }
    public string ProductId { get; set; } = null!;
    public int ManufacturerId { get; set; }
    public string ClientOwnedIndicator { get; set; } = null!;
    public short LineItemNumber { get; set; }
    public string SerialNumber { get; set; } = null!;
}
