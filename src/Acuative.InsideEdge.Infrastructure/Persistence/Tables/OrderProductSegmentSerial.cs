namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.order_prod_seg_ser (legacy table, all columns).</summary>
internal sealed class OrderProductSegmentSerial
{
    public int OpsTicketNumber { get; set; }
    public string ProductTypeCode { get; set; } = null!;
    public string ProductId { get; set; } = null!;
    public int ManufacturerId { get; set; }
    public string ClientOwnedIndicator { get; set; } = null!;
    public short RentalYears { get; set; }
    public string SerialNumber { get; set; } = null!;
    public string? LeftOnSiteIndicator { get; set; }
    public string? StatusCode { get; set; }
    public string StatusTypeIndicator { get; set; } = null!;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
    public decimal UnitCost { get; set; }
    public DateTime? PurchaseDate { get; set; }
    public DateTime CreatedDateTime { get; set; }
}
