namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.emp_rma_seg (legacy table, all columns).</summary>
internal sealed class EmployeeRmaSegment
{
    public int EmployeeRmaNumber { get; set; }
    public string ProductId { get; set; } = null!;
    public int ManufacturerId { get; set; }
    public int ClientId { get; set; }
    public string ContractCode { get; set; } = null!;
    public int? OpsTicketNumber { get; set; }
    public DateTime? ReconciledDate { get; set; }
    public string ClientOwnedIndicator { get; set; } = null!;
    public string StatusCode { get; set; } = null!;
    public string StatusTypeIndicator { get; set; } = null!;
    public int QuantityToReturnGn { get; set; }
    public int QuantityToReturnBn { get; set; }
    public int QuantityToReturnGs { get; set; }
    public int QuantityToReturnBs { get; set; }
    public int QuantityToReturnGr { get; set; }
    public int QuantityReturnedGn { get; set; }
    public int QuantityReturnedBn { get; set; }
    public int QuantityReturnedGs { get; set; }
    public int QuantityReturnedBs { get; set; }
    public int QuantityReturnedGr { get; set; }
    public string? Comments { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
    public decimal UnitCostGn { get; set; }
    public decimal UnitCostBn { get; set; }
    public decimal UnitCostGs { get; set; }
    public decimal UnitCostBs { get; set; }
    public decimal UnitCostGr { get; set; }
}
