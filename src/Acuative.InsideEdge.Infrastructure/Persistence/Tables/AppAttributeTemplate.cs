namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.app_attribute_template (legacy table, all columns).</summary>
internal sealed class AppAttributeTemplate
{
    public int TemplateId { get; set; }
    public string TemplateName { get; set; } = null!;
    public string ActiveIndicator { get; set; } = null!;
    public int? SequenceNumber { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
    public string? TableName { get; set; }
}
