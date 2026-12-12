namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.order_labor: the labor ticket columns the portal reads (read-only; the legacy procedures write the table).</summary>
internal sealed class OrderLabor
{
    public int OlsTicketNumber { get; set; }
    public int OrderNumber { get; set; }
    public int? ClientId { get; set; }
    public string? ContractCode { get; set; }
    public string ServiceTypeCode { get; set; } = null!;
    public string OrderLaborTypeCode { get; set; } = null!;
    public string StatusCode { get; set; } = null!;
    public DateTime EnteredDate { get; set; }
    public int? PreviousOlsTicketNumber { get; set; }
    public string? MobileStatusIndicator { get; set; }
    public byte[] RowVersion { get; set; } = null!;
}
