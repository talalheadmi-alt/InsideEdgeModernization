namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.tax_code_type (legacy table, all columns).</summary>
internal sealed class TaxCodeType
{
    public string Code { get; set; } = null!;
    public string TaxCodeTypeCategory { get; set; } = null!;
    public string? TaxCodeTypeDescription { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
}
