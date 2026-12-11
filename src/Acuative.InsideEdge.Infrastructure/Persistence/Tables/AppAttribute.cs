namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.app_attribute (legacy table, all columns).</summary>
internal sealed class AppAttribute
{
    public int TemplateId { get; set; }
    public int AttributeId { get; set; }
    public string AttributeName { get; set; } = null!;
    public string? AttributeDescription { get; set; }
    public int DataTypeId { get; set; }
    public int DataValidationId { get; set; }
    public string ActiveIndicator { get; set; } = null!;
    public object? DefaultValue { get; set; }
    public int? SequenceNumber { get; set; }
    public string? IsEditable { get; set; }
    public string? IsScreenVisible { get; set; }
    public string? IsClientVisible { get; set; }
    public string? IsReportable { get; set; }
    public int? LastUpdateUserId { get; set; }
    public DateTime? LastUpdateDateTime { get; set; }
    public byte[]? RowVersion { get; set; }
}
