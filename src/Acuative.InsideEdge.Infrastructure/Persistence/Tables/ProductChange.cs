namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.prod_chg (legacy table, all columns).</summary>
internal sealed class ProductChange
{
    public string ProductId { get; set; } = null!;
    public int ManufacturerId { get; set; }
    public DateTime LastChangedDateTime { get; set; }
    public string? OldBundledProductIndicator { get; set; }
    public string? NewBundledProductIndicator { get; set; }
    public string? OldProductInventoryTypeCode { get; set; }
    public string? NewProductInventoryTypeCode { get; set; }
    public string? OldCountableIndicator { get; set; }
    public string? NewCountableIndicator { get; set; }
    public string? OldActiveIndicator { get; set; }
    public string? NewActiveIndicator { get; set; }
    public decimal OldManufacturerListPrice { get; set; }
    public decimal NewManufacturerListPrice { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
    public string? MergedToProductId { get; set; }
    public int? MergedToManufacturerId { get; set; }
    public string OldSerialIndicator { get; set; } = null!;
    public string NewSerialIndicator { get; set; } = null!;
    public string? OldTaxCodeType { get; set; }
    public string? NewTaxCodeType { get; set; }
    public string? OldMaintenanceTaxCodeType { get; set; }
    public string? NewMaintenanceTaxCodeType { get; set; }
    public string? OldProduct360ConsumableIndicator { get; set; }
    public string? NewProduct360ConsumableIndicator { get; set; }
}
