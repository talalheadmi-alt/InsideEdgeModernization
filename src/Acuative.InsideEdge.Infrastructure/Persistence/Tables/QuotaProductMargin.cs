namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.quota_prod_margin_pct (legacy table, all columns): the quota retirement percent of a product margin.</summary>
internal sealed class QuotaProductMargin
{
    public int MarginIndicator { get; set; }
    public decimal MarginPercent { get; set; }
    public decimal QuotaRetirementPercent { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
}
