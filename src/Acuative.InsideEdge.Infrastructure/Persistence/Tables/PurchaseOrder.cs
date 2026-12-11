namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.purchase_order (legacy table, all columns).</summary>
internal sealed class PurchaseOrder
{
    public int PoNumber { get; set; }
    public string? TermsCode { get; set; }
    public int? ContactId { get; set; }
    public int? VendorId { get; set; }
    public string PoType { get; set; } = null!;
    public int? ClientId { get; set; }
    public string? ContractCode { get; set; }
    public DateTime? EnteredDate { get; set; }
    public string? ShipToName { get; set; }
    public string? ShipToAddress1 { get; set; }
    public string? ShipToAddress2 { get; set; }
    public string? ShipToCity { get; set; }
    public string? ShipToState { get; set; }
    public string? ShipToZip { get; set; }
    public string? ShipToCountry { get; set; }
    public string? ShipToContact { get; set; }
    public DateTime? ReconciledDate { get; set; }
    public string? PoReference { get; set; }
    public string? FobTerms { get; set; }
    public int? OpsTicketNumber { get; set; }
    public int? WarehouseId { get; set; }
    public int EnteredBy { get; set; }
    public string? VendorComments { get; set; }
    public string StatusCode { get; set; } = null!;
    public string StatusTypeIndicator { get; set; } = null!;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
    public int? BillToContact { get; set; }
    public string? CurrencyCode { get; set; }
}
