namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.subclient (legacy table, all columns).</summary>
internal sealed class Subclient
{
    public int SubclientId { get; set; }
    public int ClientId { get; set; }
    public string SubclientName { get; set; } = null!;
    public string ActiveIndicator { get; set; } = null!;
    public string? GroupInvoiceIndicator { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
    public int? AccountingCustomerCode { get; set; }
}
