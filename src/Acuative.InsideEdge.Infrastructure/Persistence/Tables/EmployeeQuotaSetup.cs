namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.emp_quota_setup (legacy table, all columns).</summary>
internal sealed class EmployeeQuotaSetup
{
    public DateTime EffectiveDate { get; set; }
    public int EmployeeId { get; set; }
    public decimal QuotaAmount { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
    public decimal ServiceOldClientMultiplier { get; set; } = 1m;
    public decimal ServiceGrowthMultiplier { get; set; } = 1.25m;
    public decimal ServiceNewClientMultiplier { get; set; } = 1.5m;
    public decimal MaintenanceVnetMultiplier { get; set; } = 1m;
    public decimal MaintenanceVnetPlusMultiplier { get; set; } = 0.65m;
    public decimal MaintenanceOldClientMultiplier { get; set; } = 0.5m;
    public decimal MaintenanceGrowthMultiplier { get; set; } = 1.5m;
    public decimal MaintenanceNewClientMultiplier { get; set; } = 2m;
}
