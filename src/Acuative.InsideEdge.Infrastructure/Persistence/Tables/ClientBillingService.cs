namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.cc_billing_service (legacy table, all columns): the service types billed on a client contract.</summary>
internal sealed class ClientBillingService
{
    public int ClientId { get; set; }
    public string ContractCode { get; set; } = null!;
    public short InvoiceOption { get; set; }
    public string ServiceTypeCode { get; set; } = null!;
    public string ReportableIndicator { get; set; } = null!;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
}
