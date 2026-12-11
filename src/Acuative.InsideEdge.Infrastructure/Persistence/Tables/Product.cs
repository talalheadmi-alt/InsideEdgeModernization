namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.product (legacy table, all columns).</summary>
internal sealed class Product
{
    public string ProductId { get; set; } = null!;
    public int ManufacturerId { get; set; }
    public string ProductDescription { get; set; } = null!;
    public string ProductInventoryTypeCode { get; set; } = null!;
    public string? StockingCode { get; set; }
    public string? ProductClassCode { get; set; }
    public string SerialIndicator { get; set; } = null!;
    public decimal ManufacturerListPrice { get; set; }
    public decimal LastCost { get; set; }
    public decimal CommissionBaseAmount { get; set; }
    public string? CountableIndicator { get; set; }
    public string ActiveIndicator { get; set; } = null!;
    public string? Comments { get; set; }
    public string WebTechOrderIndicator { get; set; } = null!;
    public int TechOrderQuantity { get; set; }
    public string BundledProductIndicator { get; set; } = null!;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
    public int IdentityProductId { get; set; }
    public int EnteredBy { get; set; }
    public DateTime EnteredDate { get; set; }
    public string? TaxCodeType { get; set; }
    public string? MaintenanceTaxCodeType { get; set; }
    public string? Product360ConsumableIndicator { get; set; }
    public string? ProductName { get; set; }
}
