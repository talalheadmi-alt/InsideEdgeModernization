namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.prod_xfer_seg (legacy table, all columns).</summary>
internal sealed class ProductTransferSegment
{
    public int ProductTransferNumber { get; set; }
    public string ProductId { get; set; } = null!;
    public int ManufacturerId { get; set; }
    public short LineItemNumber { get; set; }
    public int? FromClientId { get; set; }
    public string? FromContractCode { get; set; }
    public int? ToClientId { get; set; }
    public string? ToContractCode { get; set; }
    public int QuantityTransferFromGn { get; set; }
    public int QuantityTransferFromBn { get; set; }
    public int QuantityTransferFromGs { get; set; }
    public int QuantityTransferFromBs { get; set; }
    public int QuantityTransferFromGr { get; set; }
    public int QuantityTransferToGn { get; set; }
    public int QuantityTransferToBn { get; set; }
    public int QuantityTransferToGs { get; set; }
    public int QuantityTransferToBs { get; set; }
    public int QuantityTransferToGr { get; set; }
    public string? Comments { get; set; }
    public decimal UnitCost { get; set; }
    public string? GlAccountNumberExpense { get; set; }
    public DateTime? GlExportToAccountingDate { get; set; }
    public string? ReasonCode { get; set; }
    public string? ReasonCodeType { get; set; }
    public byte? UnitCostAdjustmentCode { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
}
