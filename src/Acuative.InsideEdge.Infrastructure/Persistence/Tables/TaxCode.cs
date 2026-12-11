namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.tax_code (legacy table, all columns).</summary>
internal sealed class TaxCode
{
    public int TaxCodeId { get; set; }
    public string Code { get; set; } = null!;
    public string TaxCodeType { get; set; } = null!;
    public string? TaxCodeDescription { get; set; }
    public int? TransactionType { get; set; }
    public int? ServiceType { get; set; }
    public string? CommunicationIndicator { get; set; }
    public string? Comments { get; set; }
    public DateTime EnteredDateTime { get; set; }
    public string ActiveIndicator { get; set; } = null!;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
}
