namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.order_labor_comments (legacy table, all columns; read-only: usp_UpdateOrderLaborComment writes it).</summary>
internal sealed class OrderLaborComment
{
    public int OlsTicketNumber { get; set; }
    public string CommentTypeCode { get; set; } = null!;
    public DateTime CommentDate { get; set; }
    public string Comments { get; set; } = null!;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
    public decimal WorkHours { get; set; }
    public DateTime? WorkDate { get; set; }
    public string? LaborCode { get; set; }
    public int? CompletedBy { get; set; }
    public DateTime? CompletedDate { get; set; }
    public string? OrderLaborTypeCode { get; set; }
    public string? WorkflowStatusCode { get; set; }
    public DateTime EnteredDate { get; set; }
}
