namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.recv_seg: the key and owner columns of a receipt line (read-only).</summary>
internal sealed class ReceivingSegment
{
    public int ReceivingNumber { get; set; }
    public string ProductId { get; set; } = null!;
    public int ManufacturerId { get; set; }
    public string ClientOwnedIndicator { get; set; } = null!;
    public short LineItemNumber { get; set; }
    public int? ClientId { get; set; }
    public string? ContractCode { get; set; }
}
