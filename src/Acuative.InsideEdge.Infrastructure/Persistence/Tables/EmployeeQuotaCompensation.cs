namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.emp_quota_comp (legacy table, all columns; read-only: usp_sales_commission_save writes it).</summary>
internal sealed class EmployeeQuotaCompensation
{
    public decimal PeriodMonth { get; set; }
    public decimal PeriodYear { get; set; }
    public int EmployeeId { get; set; }
    public decimal ProductRevenue { get; set; }
    public decimal ProductQuotaValue { get; set; }
    public decimal ServiceRevenue { get; set; }
    public decimal ContractRevenue { get; set; }
    public decimal CommissionEarned { get; set; }
    public decimal ProductQuotaValueAdjustment { get; set; }
    public decimal ServiceRevenueAdjustment { get; set; }
    public decimal ContractRevenueAdjustment { get; set; }
    public string PrintIndicator { get; set; } = null!;
    public string? AdjustmentComments { get; set; }
    public DateTime? PrintDate { get; set; }
    public string? CommissionLockedIndicator { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
    public decimal SmartNetRevenue { get; set; }
    public decimal SmartNetCost { get; set; }
    public decimal ProductCost { get; set; }
}
