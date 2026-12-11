namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.prod_xfer (legacy table, all columns).</summary>
internal sealed class ProductTransfer
{
    public int ProductTransferNumber { get; set; }
    public int? OlsTicketNumber { get; set; }
    public int? ToWarehouseId { get; set; }
    public int? FromWarehouseId { get; set; }
    public DateTime ProductTransferDate { get; set; }
    public string? Comments { get; set; }
    public string? TransactionCode { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
    public int? SiteId { get; set; }
    public int? VendorId { get; set; }
}
