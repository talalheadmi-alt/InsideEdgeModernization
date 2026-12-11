namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.client (legacy table, all columns).</summary>
internal sealed class Client
{
    public int ClientId { get; set; }
    public string ClientName { get; set; } = null!;
    public string? ClientAddress1 { get; set; }
    public string? ClientAddress2 { get; set; }
    public string? ClientCity { get; set; }
    public string? ClientState { get; set; }
    public string? ClientZip { get; set; }
    public string ClientCountry { get; set; } = null!;
    public string ClientPhoneNumber { get; set; } = null!;
    public string? ClientPhoneExtension { get; set; }
    public string ActiveIndicator { get; set; } = null!;
    public DateTime? InitialDate { get; set; }
    public string? AccountTypeCode { get; set; }
    public string? ClientWebAddress { get; set; }
    public string? GeographicScope { get; set; }
    public string? BusinessTypeCode { get; set; }
    public int? NumberOfSites { get; set; }
    public decimal EstimatedAnnualRevenueAmount { get; set; }
    public string? TaxExemptFormIndicator { get; set; }
    public decimal CreditLimitAmount { get; set; }
    public string? FederalTaxId { get; set; }
    public string? CreditApplicationIndicator { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
    public string? BillToName1 { get; set; }
    public string? BillToAddress11 { get; set; }
    public string? BillToAddress21 { get; set; }
    public string? BillToCity1 { get; set; }
    public string? BillToState1 { get; set; }
    public string? BillToZip1 { get; set; }
    public string? BillToCountry1 { get; set; }
    public string? BillToPhoneNumber1 { get; set; }
    public string? BillToPhoneExtension1 { get; set; }
    public string? BillToFaxNumber1 { get; set; }
    public string? BillToAttentionTo1 { get; set; }
    public string? BillToEmail1 { get; set; }
    public string? BillToCcEmail1 { get; set; }
    public string? BillToName2 { get; set; }
    public string? BillToAddress12 { get; set; }
    public string? BillToAddress22 { get; set; }
    public string? BillToCity2 { get; set; }
    public string? BillToState2 { get; set; }
    public string? BillToZip2 { get; set; }
    public string? BillToCountry2 { get; set; }
    public string? BillToPhoneNumber2 { get; set; }
    public string? BillToPhoneExtension2 { get; set; }
    public string? BillToFaxNumber2 { get; set; }
    public string? BillToAttentionTo2 { get; set; }
    public string? BillToEmail2 { get; set; }
    public string? BillToCcEmail2 { get; set; }
    public string ResellerIndicator { get; set; } = null!;
    public int? FnClientId { get; set; }
}
