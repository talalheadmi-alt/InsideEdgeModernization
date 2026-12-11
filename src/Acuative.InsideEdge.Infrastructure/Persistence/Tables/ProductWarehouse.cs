namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.prod_whse (legacy table, all columns).</summary>
internal sealed class ProductWarehouse
{
    public int WarehouseId { get; set; }
    public string ProductId { get; set; } = null!;
    public int ManufacturerId { get; set; }
    public int ClientId { get; set; }
    public string ContractCode { get; set; } = null!;
    public string ClientOwnedIndicator { get; set; } = null!;
    public int QuantityGn { get; set; }
    public int QuantityBn { get; set; }
    public int QuantityGs { get; set; }
    public int QuantityBs { get; set; }
    public int QuantityGr { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
    public decimal UnitCostGn { get; set; }
    public decimal UnitCostBn { get; set; }
    public decimal UnitCostGs { get; set; }
    public decimal UnitCostBs { get; set; }
    public decimal UnitCostGr { get; set; }
}
