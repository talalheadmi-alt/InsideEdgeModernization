namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.client_contract (legacy table, all columns; web_pw not mapped (sensitive)).</summary>
internal sealed class ClientContract
{
    public int ClientId { get; set; }
    public string ContractCode { get; set; } = null!;
    public int? SubclientId { get; set; }
    public string? TermsCode { get; set; }
    public decimal ContractAmount { get; set; }
    public DateTime EffectiveDate { get; set; }
    public DateTime EndDate { get; set; }
    public short? BillingIncrement { get; set; }
    public string? ProductSupplier { get; set; }
    public string? FinalizedIndicator { get; set; }
    public string? TechRepresents { get; set; }
    public string? AutoRenewableIndicator { get; set; }
    public string? ContractName { get; set; }
    public string? ServiceDescription { get; set; }
    public string? BillToName1 { get; set; }
    public string? BillToPhoneNumber1 { get; set; }
    public string? BillToFaxNumber1 { get; set; }
    public string? BillToEmail1 { get; set; }
    public string? BillToAddress11 { get; set; }
    public string? BillToAddress21 { get; set; }
    public string? BillToCity1 { get; set; }
    public string? BillToName2 { get; set; }
    public string? BillToState1 { get; set; }
    public string? BillToZip1 { get; set; }
    public string? BillToPhoneNumber2 { get; set; }
    public string? BillToFaxNumber2 { get; set; }
    public string? BillToAttentionTo1 { get; set; }
    public string? BillToEmail2 { get; set; }
    public string? BillToAddress12 { get; set; }
    public string? BillToAddress22 { get; set; }
    public string? BillToCity2 { get; set; }
    public string? BillToState2 { get; set; }
    public string? BillToZip2 { get; set; }
    public string? BillToAttentionTo2 { get; set; }
    public string? MaintenanceIndicator { get; set; }
    public string? BillToPhoneExtension1 { get; set; }
    public string? BillToPhoneExtension2 { get; set; }
    public string? BillToCountry1 { get; set; }
    public string? BillToCountry2 { get; set; }
    public int? AccountingCustomerCode { get; set; }
    public string ShowSerialIndicator { get; set; } = null!;
    public string ShowProblemResolutionIndicator { get; set; } = null!;
    public string ExportFileIndicator { get; set; } = null!;
    public string InvoiceSummaryIndicator { get; set; } = null!;
    public string DispatchServiceIndicator { get; set; } = null!;
    public string RemedyIndicator { get; set; } = null!;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
    public int EnteredBy { get; set; }
    public int IdentityContractId { get; set; }
    public string? ServiceDeliveryLevelCode { get; set; }
    public string Cc360ValidIndicator { get; set; } = null!;
    public string? UsaTaxExemptIndicator { get; set; }
    public string? CaTaxExemptIndicator { get; set; }
    public string? UsaTaxExemptCode { get; set; }
    public string? CaTaxExemptCode { get; set; }
    public string? BillToCcEmail1 { get; set; }
    public string? BillToCcEmail2 { get; set; }
    public string? ResellerIndicator { get; set; }
    public string? ClientUserId { get; set; }
}
