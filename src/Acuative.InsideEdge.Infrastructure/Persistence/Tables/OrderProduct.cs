namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.order_product (legacy table, all columns).</summary>
internal sealed class OrderProduct
{
    public int OpsTicketNumber { get; set; }
    public int? OlsTicketNumber { get; set; }
    public int WarehouseId { get; set; }
    public int? ClientId { get; set; }
    public string? ContractCode { get; set; }
    public short? InvoiceOption { get; set; }
    public string ServiceTypeCode { get; set; } = null!;
    public string? CustomerPoNumber { get; set; }
    public int OrderNumber { get; set; }
    public int? InvoiceNumber { get; set; }
    public DateTime EnteredDate { get; set; }
    public DateTime? DueDate { get; set; }
    public string? ShipCode { get; set; }
    public DateTime? ShipDate { get; set; }
    public decimal? FreightCost { get; set; }
    public string? Comments { get; set; }
    public short? NumberOfBoxes { get; set; }
    public decimal? TotalWeight { get; set; }
    public string? StagingStatusCode { get; set; }
    public string? StagingStatusTypeIndicator { get; set; }
    public string? StagingComments { get; set; }
    public DateTime? StagingDate { get; set; }
    public string? BillingApprovalIndicator { get; set; }
    public string? ShipToName { get; set; }
    public string? ShipToAddress1 { get; set; }
    public string? ShipToAddress2 { get; set; }
    public string? ShipToCity { get; set; }
    public string? ShipToState { get; set; }
    public string? ShipToZip { get; set; }
    public string? ShipToPhoneNumber { get; set; }
    public string? ShipToContact { get; set; }
    public string? StagingIndicator { get; set; }
    public string StatusCode { get; set; } = null!;
    public string StatusTypeIndicator { get; set; } = null!;
    public string? EscalationIndicator { get; set; }
    public string? AirbillNumber { get; set; }
    public string? ShipToCountry { get; set; }
    public decimal SalesTax { get; set; }
    public decimal FreightCharge { get; set; }
    public int? PreviousOpsTicketNumber { get; set; }
    public string HoldIndicator { get; set; } = null!;
    public decimal? FreightTaxAmount { get; set; } = 0m;
    public int? MasterOpsTicketNumber { get; set; }
    public int EnteredBy { get; set; }
    public int? ShippedBy { get; set; }
    public string ShipToLocationCode { get; set; } = null!;
    public string? GlAccountNumberFreightRevenue { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
    public string? ShipToContactEmail1 { get; set; }
    public string? ShipToContactEmail2 { get; set; }
    public decimal TaxableAmount { get; set; }
    public DateTime CreatedDateTime { get; set; }
    public int? ServiceRequestId { get; set; }
    public int? CcWorkflowId { get; set; }
    public int? CcWorkflowStepId { get; set; }
    public string? WorkflowReadyIndicator { get; set; }
    public int? CcProjectId { get; set; }
    public string? TicketCustomerReferenceNumber { get; set; }
}
