namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.bundled_prod (legacy table, all columns).</summary>
internal sealed class BundledProduct
{
    public string BundledProductId { get; set; } = null!;
    public int BundledManufacturerId { get; set; }
    public string ProductId { get; set; } = null!;
    public int ManufacturerId { get; set; }
    public int Quantity { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
}
