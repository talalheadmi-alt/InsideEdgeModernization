namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.emp_quota_percentages (legacy table, all columns).</summary>
internal sealed class EmployeeQuotaPercentage
{
    public decimal MinimumPercentValue { get; set; }
    public decimal MaximumPercentValue { get; set; }
    public decimal DollarPerPercentagePoint { get; set; }
    public int EmployeeId { get; set; }
    public DateTime? EffectiveDate { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
}
