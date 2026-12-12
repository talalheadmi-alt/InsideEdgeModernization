namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.order_prod_seg: the key and owner columns of a product ticket line the portal reads (read-only).</summary>
internal sealed class OrderProductSegment
{
    public int OpsTicketNumber { get; set; }
    public string ProductId { get; set; } = null!;
    public int ManufacturerId { get; set; }
    public string ClientOwnedIndicator { get; set; } = null!;
    public string ProductTypeCode { get; set; } = null!;
    public short RentalYears { get; set; }
    public int? ClientId { get; set; }
    public string? ContractCode { get; set; }
}
